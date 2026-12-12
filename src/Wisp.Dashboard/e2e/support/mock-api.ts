import type { Page, Route } from '@playwright/test';
import type {
	ApiKeyDto,
	GetCurrentUserResponse,
	GetGuildChannelsResponse,
	GetGuildResponse,
	GetJoinRolesConfigResponse,
	GetTempVoiceConfigResponse,
	GetVersionResponse,
	ProblemDetails,
	RoleDto,
	TempChannelInfo,
	TempVoiceEvent,
	UserGuildDto
} from '../../src/lib/api/v1/types.gen';
import {
	apiKey,
	CATEGORY_ID,
	guild,
	guildChannels,
	guildRoles,
	HUB_ID,
	joinRolesConfig,
	tempVoiceConfig,
	user,
	userGuild,
	version
} from './data';

export type RecordedRequest = { method: string; path: string; search: string; body: unknown };

type Reply = { status: number; body?: unknown };
type Override = Reply | ((request: RecordedRequest) => Reply | Promise<Reply>);

/**
 * A fake Wisp API for one page. REST calls are answered with `page.route`; the temp voice event
 * stream is faked inside the page (see `sseShim`), since a routed response can't stay open.
 *
 * Tests change the fields below to set up what the API returns, before or after navigating.
 */
export class MockApi {
	/** `null` = logged out */
	user: GetCurrentUserResponse | null = user();
	version: GetVersionResponse = version();
	guilds: UserGuildDto[] = [
		userGuild('1', 'Night Owls'),
		userGuild('2', 'Pixel Pals'),
		userGuild('3', 'Book Club', { botJoined: false }),
		userGuild('4', 'Someone Else’s Server', { canManage: false })
	];
	/** defaults to the number of `guilds` */
	guildsTotal: number | undefined;
	guildDetails = new Map<string, GetGuildResponse>([
		['1', guild('1', 'Night Owls')],
		['2', guild('2', 'Pixel Pals')]
	]);
	channels = new Map<string, GetGuildChannelsResponse>([
		['1', guildChannels()],
		['2', guildChannels({ hub: null, category: null })]
	]);
	tempVoice = new Map<string, GetTempVoiceConfigResponse>([
		['1', tempVoiceConfig()],
		['2', tempVoiceConfig({ guildId: '2', enabled: false, channelId: null, categoryId: null })]
	]);
	roles = new Map<string, RoleDto[]>([
		['1', guildRoles('1')],
		['2', guildRoles('2')]
	]);
	joinRoles = new Map<string, GetJoinRolesConfigResponse>([
		['1', joinRolesConfig()],
		['2', joinRolesConfig({ enabled: false, roleIds: [] })]
	]);
	/** channels sent in the snapshot when the event stream connects; no entry = no snapshot */
	liveChannels = new Map<string, TempChannelInfo[]>();
	/** HTTP status the event stream answers with, per guild (default 200) */
	streamStatus = new Map<string, number>();
	apiKeys: ApiKeyDto[] = [];
	apiKeyLimit = 10;
	/** the full key the next created API key gets */
	nextApiKey = 'wisp_3f9a1c7e5b2d4f6a8c0e1b3d5f7a9c2e4b6d8f0a1c3e5b7d9f2a4c6e8b0d1f3a';

	readonly log: RecordedRequest[] = [];
	readonly streamConnections: string[] = [];
	#overrides = new Map<string, Override>();

	constructor(private readonly page: Page) {}

	async install() {
		await this.page.exposeFunction('__wispSseConnect', (guildId: string) => {
			this.streamConnections.push(guildId);
			const channels = this.liveChannels.get(guildId);
			const config = this.tempVoice.get(guildId);
			return {
				status: this.streamStatus.get(guildId) ?? 200,
				events: channels
					? [
							{
								type: 'snapshot',
								config: { guildId, ...config },
								channels
							} satisfies TempVoiceEvent
						]
					: []
			};
		});
		await this.page.addInitScript(sseShim);
		await this.page.route('**/api/v1/**', (route) => this.#handle(route));
		// avatars and icons in the fake data; failing them fast shows the fallbacks
		await this.page.route('https://cdn.wisp.test/**', (route) => route.abort());
	}

	/** answers `METHOD /path` with this instead, until cleared with `reset` */
	override(method: string, path: string, reply: Override) {
		this.#overrides.set(`${method} ${path}`, reply);
	}

	reset(method: string, path: string) {
		this.#overrides.delete(`${method} ${path}`);
	}

	/** holds `METHOD /path` until `release` is called, to look at the page while it's waiting */
	hold(method: string, path: string) {
		let release!: () => void;
		const released = new Promise<void>((resolve) => (release = resolve));
		this.#overrides.set(`${method} ${path}`, async (request) => {
			await released;
			this.reset(method, path);
			return this.#respond(request);
		});
		return release;
	}

	requests(method: string, path: string) {
		return this.log.filter((r) => r.method === method && r.path === path);
	}

	count(method: string, path: string) {
		return this.requests(method, path).length;
	}

	/** pushes an event down the open event stream of a guild */
	async sendEvent(guildId: string, ...events: TempVoiceEvent[]) {
		await this.page.waitForFunction((id) => window.__wispSse.isOpen(id), guildId);
		await this.page.evaluate(
			([id, events]) => events.forEach((e) => window.__wispSse.send(id, e)),
			[guildId, events] as const
		);
	}

	/** the server closes the event stream of a guild */
	async closeStream(guildId: string) {
		await this.page.waitForFunction((id) => window.__wispSse.isOpen(id), guildId);
		await this.page.evaluate((id) => window.__wispSse.close(id), guildId);
	}

	async #handle(route: Route) {
		const request = route.request();
		const url = new URL(request.url());
		const cors = {
			'access-control-allow-origin': (await request.headerValue('origin')) ?? '*',
			'access-control-allow-credentials': 'true',
			'access-control-allow-methods': 'GET, POST, PUT, DELETE',
			'access-control-allow-headers': 'content-type'
		};

		if (request.method() === 'OPTIONS') {
			await route.fulfill({ status: 204, headers: cors });
			return;
		}

		const recorded: RecordedRequest = {
			method: request.method(),
			path: url.pathname,
			search: url.search,
			body: request.postData() ? (request.postDataJSON() as unknown) : undefined
		};
		this.log.push(recorded);

		const override = this.#overrides.get(`${recorded.method} ${recorded.path}`);
		const reply = override
			? typeof override === 'function'
				? await override(recorded)
				: override
			: this.#respond(recorded);

		if (typeof reply.body === 'string') {
			await route.fulfill({
				status: reply.status,
				headers: cors,
				contentType: 'text/html',
				body: reply.body
			});
		} else if (reply.body === undefined) {
			await route.fulfill({ status: reply.status, headers: cors });
		} else {
			await route.fulfill({ status: reply.status, headers: cors, json: reply.body });
		}
	}

	#respond({ method, path, body }: RecordedRequest): Reply {
		const segments = path.replace(/^\/api\/v1\//, '').split('/');
		const route = `${method} ${segments.map((s, i) => (segments[i - 1] === 'guilds' ? ':id' : s)).join('/')}`;
		const id = segments[1];

		switch (route) {
			case 'GET auth/login':
				return page('Log in with Discord (mock)');
			case 'POST auth/logout':
				this.user = null;
				return { status: 204 };
			case 'GET version':
				return { status: 200, body: this.version };
			case 'GET users/@me':
				return this.user ? { status: 200, body: this.user } : unauthorized();
			case 'GET users/@me/guilds':
				return this.user
					? {
							status: 200,
							body: { total: this.guildsTotal ?? this.guilds.length, guilds: this.guilds }
						}
					: unauthorized();
		}

		if (!this.user && route !== 'GET guilds/:id/invite') return unauthorized();

		const deleteKey = /^DELETE users\/@me\/api-keys\/([^/]+)$/.exec(route);
		if (deleteKey) {
			const before = this.apiKeys.length;
			this.apiKeys = this.apiKeys.filter((k) => k.id !== deleteKey[1]);
			return this.apiKeys.length < before ? { status: 204 } : notFound();
		}

		switch (route) {
			case 'GET users/@me/api-keys':
				return { status: 200, body: { keys: this.apiKeys, limit: this.apiKeyLimit } };
			case 'POST users/@me/api-keys': {
				const request = body as {
					name?: string;
					expiresInDays?: number | null;
				};
				const name = request.name?.trim() ?? '';
				if (!name) {
					return {
						status: 400,
						body: { ...problem(400), errors: [{ name: 'name', reason: 'Give the key a name.' }] }
					};
				}
				const key = this.nextApiKey;
				const created = apiKey(`k${this.apiKeys.length + 1}`, name, {
					prefix: key.slice(0, 13),
					createdAt: new Date().toISOString(),
					expiresAt: request.expiresInDays
						? new Date(Date.now() + request.expiresInDays * 86_400_000).toISOString()
						: null
				});
				this.apiKeys = [created, ...this.apiKeys];
				return { status: 201, body: { key, apiKey: created } };
			}
			case 'GET guilds/:id/invite':
				return page(`Add Wisp to server ${id} (mock)`);
			case 'GET guilds/:id': {
				const guild = this.guildDetails.get(id);
				return guild ? { status: 200, body: guild } : notFound();
			}
			case 'GET guilds/:id/channels': {
				const channels = this.channels.get(id);
				return channels ? { status: 200, body: channels } : notFound();
			}
			case 'GET guilds/:id/roles': {
				const roles = this.roles.get(id);
				return roles ? { status: 200, body: { total: roles.length, roles } } : notFound();
			}
			case 'GET guilds/:id/join-roles': {
				const config = this.joinRoles.get(id);
				return config ? { status: 200, body: config } : notFound();
			}
			case 'PUT guilds/:id/join-roles': {
				const { enabled, roleIds } = body as { enabled: boolean; roleIds: string[] };
				const config = {
					...this.joinRoles.get(id),
					enabled,
					roleIds,
					updatedAt: new Date().toISOString()
				};
				this.joinRoles.set(id, config);
				return { status: 200, body: config };
			}
			case 'GET guilds/:id/temp-voice': {
				const config = this.tempVoice.get(id);
				return config ? { status: 200, body: config } : notFound();
			}
			case 'PUT guilds/:id/temp-voice': {
				// like the real API: enabling creates the hub and its category, disabling deletes them
				const { enabled } = body as { enabled: boolean };
				const config = enabled
					? tempVoiceConfig({ guildId: id, updatedAt: new Date().toISOString() })
					: tempVoiceConfig({
							guildId: id,
							enabled: false,
							channelId: null,
							categoryId: null,
							updatedAt: new Date().toISOString()
						});
				this.tempVoice.set(id, config);
				this.channels.set(id, guildChannels(enabled ? {} : { hub: null, category: null }));
				return { status: 200, body: config };
			}
		}

		return notFound();
	}
}

export const problem = (status: number, detail?: string): ProblemDetails => ({
	status,
	title: 'Request failed',
	detail
});

const unauthorized = (): Reply => ({ status: 401, body: problem(401) });
const notFound = (): Reply => ({ status: 404, body: problem(404) });
const page = (title: string): Reply => ({
	status: 200,
	body: `<!doctype html><title>${title}</title><h1>${title}</h1>`
});

export { CATEGORY_ID, HUB_ID };

declare global {
	interface Window {
		__wispSse: {
			isOpen(guildId: string): boolean;
			send(guildId: string, event: TempVoiceEvent): void;
			close(guildId: string): void;
		};
		__wispSseConnect(guildId: string): Promise<{ status: number; events: TempVoiceEvent[] }>;
	}
}

/**
 * Runs in the page before the app: answers the temp voice event stream with a response that stays
 * open, so tests can push events into it. Everything else goes to the real `fetch` (and `page.route`).
 */
function sseShim() {
	const streams = new Map<string, ReadableStreamDefaultController<Uint8Array>>();
	const encoder = new TextEncoder();
	const frame = (event: unknown) => encoder.encode(`data: ${JSON.stringify(event)}\n\n`);
	const realFetch = window.fetch.bind(window);

	window.__wispSse = {
		isOpen: (id) => streams.has(id),
		send: (id, event) => streams.get(id)?.enqueue(frame(event)),
		close(id) {
			streams.get(id)?.close();
			streams.delete(id);
		}
	};

	window.fetch = async (input, init) => {
		const url = input instanceof Request ? input.url : String(input);
		const match = /\/api\/v1\/guilds\/([^/]+)\/temp-voice\/events$/.exec(
			new URL(url, location.href).pathname
		);
		if (!match) return realFetch(input, init);

		const id = decodeURIComponent(match[1]);
		const signal = input instanceof Request ? input.signal : init?.signal;
		const { status, events } = await window.__wispSseConnect(id);
		if (status !== 200) return new Response(null, { status });

		let own: ReadableStreamDefaultController<Uint8Array>;
		const forget = () => {
			if (streams.get(id) === own) streams.delete(id);
		};
		const body = new ReadableStream<Uint8Array>({
			start(controller) {
				own = controller;
				streams.set(id, controller);
				events.forEach((event) => controller.enqueue(frame(event)));
			},
			cancel: forget
		});
		signal?.addEventListener('abort', () => {
			forget();
			try {
				own.error(new DOMException('The request was aborted', 'AbortError'));
			} catch {
				// already closed
			}
		});

		return new Response(body, { status: 200, headers: { 'content-type': 'text/event-stream' } });
	};
}
