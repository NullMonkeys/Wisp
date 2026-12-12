import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { TempChannelInfo, TempVoiceEvent, VoiceMember } from './api/v1/types.gen';

/** one fake connection to the event stream, fed by the test */
class FakeConnection {
	readonly guildId: string;
	readonly signal: AbortSignal;
	#onSseError?: (error: unknown) => void;
	#queue: TempVoiceEvent[] = [];
	#ended = false;
	#wake?: () => void;

	constructor(options: {
		path: { id: string };
		signal: AbortSignal;
		onSseError?: (error: unknown) => void;
	}) {
		this.guildId = options.path.id;
		this.signal = options.signal;
		this.#onSseError = options.onSseError;
		// like the real client, aborting the request ends the stream
		options.signal.addEventListener('abort', () => this.end(), { once: true });
	}

	send(...events: TempVoiceEvent[]) {
		this.#queue.push(...events);
		this.#wake?.();
	}

	/** the server closed the stream */
	end() {
		this.#ended = true;
		this.#wake?.();
	}

	/** the generated client reports failures through `onSseError`, then ends the stream */
	fail(error: unknown) {
		this.#onSseError?.(error);
		this.end();
	}

	async *stream() {
		while (true) {
			const next = this.#queue.shift();
			if (next) {
				yield next;
				continue;
			}
			if (this.#ended) return;
			await new Promise<void>((resolve) => (this.#wake = resolve));
			this.#wake = undefined;
		}
	}
}

const { connections, streamTempVoiceEvents } = vi.hoisted(() => {
	const connections: FakeConnection[] = [];
	return { connections, streamTempVoiceEvents: vi.fn() };
});

vi.mock('#lib/api/v1/sdk.gen.ts', () => ({ streamTempVoiceEvents }));

const { TempVoiceStream } = await import('./temp-voice.svelte');

const member = (id: string, name = `Member ${id}`): VoiceMember => ({
	id,
	name,
	avatarUrl: `https://cdn/${id}.png`,
	muted: false,
	deafened: false,
	streaming: false
});

const channel = (id: string, members: VoiceMember[] = []): TempChannelInfo => ({
	id,
	ownerId: members[0]?.id ?? 'owner',
	name: `Channel ${id}`,
	createdAt: '2026-12-10T10:00:00Z',
	members
});

const snapshot = (channels: TempChannelInfo[]): TempVoiceEvent => ({
	type: 'snapshot',
	config: { guildId: 'g1', enabled: true },
	channels
});

/** lets pending promises (the stream loop) settle without moving the clock */
const flush = () => vi.advanceTimersByTimeAsync(0);

const latest = () => connections[connections.length - 1];

let onConfigChange: ReturnType<typeof vi.fn<() => void>>;
let live: InstanceType<typeof TempVoiceStream>;
let disconnect: (() => void) | undefined;

beforeEach(() => {
	vi.useFakeTimers();
	// no jitter, so the backoff is exactly 1s, 2s, 4s...
	vi.spyOn(Math, 'random').mockReturnValue(0.5);

	connections.length = 0;
	streamTempVoiceEvents.mockReset();
	streamTempVoiceEvents.mockImplementation(
		(options: ConstructorParameters<typeof FakeConnection>[0]) => {
			const connection = new FakeConnection(options);
			connections.push(connection);
			return Promise.resolve({ stream: connection.stream() });
		}
	);

	onConfigChange = vi.fn<() => void>();
	live = new TempVoiceStream({ onConfigChange });
});

afterEach(() => {
	disconnect?.();
	disconnect = undefined;
	vi.useRealTimers();
	vi.restoreAllMocks();
});

async function connect(guildId = 'g1') {
	disconnect = live.connect(guildId);
	await flush();
	return latest();
}

describe('connecting', () => {
	it('starts empty and connecting', () => {
		disconnect = live.connect('g1');

		expect(live.channels).toBeNull();
		expect(live.status).toBe('connecting');
	});

	it('subscribes to the events of the guild, one attempt at a time', async () => {
		await connect('g42');

		expect(streamTempVoiceEvents).toHaveBeenCalledOnce();
		expect(streamTempVoiceEvents).toHaveBeenCalledWith(
			expect.objectContaining({ path: { id: 'g42' }, sseMaxRetryAttempts: 1 })
		);
	});

	it('goes live with the channels of the first snapshot', async () => {
		const connection = await connect();
		const channels = [channel('c1', [member('u1')])];

		connection.send(snapshot(channels));
		await flush();

		expect(live.status).toBe('live');
		expect(live.channels).toEqual(channels);
		// the page just loaded the config, so there's nothing to reload yet
		expect(onConfigChange).not.toHaveBeenCalled();
	});

	it('resets the channels when connecting to another guild', async () => {
		const first = await connect('g1');
		first.send(snapshot([channel('c1')]));
		await flush();
		disconnect?.();

		await connect('g2');

		expect(first.signal.aborted).toBe(true);
		expect(live.channels).toBeNull();
		expect(live.status).toBe('connecting');
		expect(latest().guildId).toBe('g2');
	});
});

describe('events', () => {
	async function connectWith(channels: TempChannelInfo[]) {
		const connection = await connect();
		connection.send(snapshot(channels));
		await flush();
		return connection;
	}

	it('adds a created channel', async () => {
		const connection = await connectWith([channel('c1')]);

		connection.send({ type: 'channel.created', channel: channel('c2') });
		await flush();

		expect(live.channels?.map((c) => c.id)).toEqual(['c1', 'c2']);
	});

	it('replaces a channel that was created twice instead of duplicating it', async () => {
		const connection = await connectWith([channel('c1')]);

		connection.send({ type: 'channel.created', channel: { ...channel('c1'), name: 'Renamed' } });
		await flush();

		expect(live.channels).toHaveLength(1);
		expect(live.channels?.[0].name).toBe('Renamed');
	});

	it('renames an updated channel', async () => {
		const connection = await connectWith([channel('c1'), channel('c2')]);

		connection.send({ type: 'channel.updated', channelId: 'c2', name: 'Late night' });
		await flush();

		expect(live.channels?.map((c) => c.name)).toEqual(['Channel c1', 'Late night']);
	});

	it('removes a deleted channel', async () => {
		const connection = await connectWith([channel('c1'), channel('c2')]);

		connection.send({ type: 'channel.deleted', channelId: 'c1' });
		await flush();

		expect(live.channels?.map((c) => c.id)).toEqual(['c2']);
	});

	it('adds a member who joined, once', async () => {
		const connection = await connectWith([channel('c1', [member('u1')])]);

		connection.send(
			{ type: 'member.joined', channelId: 'c1', member: member('u2') },
			{ type: 'member.joined', channelId: 'c1', member: member('u2') }
		);
		await flush();

		expect(live.channels?.[0].members.map((m) => m.id)).toEqual(['u1', 'u2']);
	});

	it('removes a member who left', async () => {
		const connection = await connectWith([channel('c1', [member('u1'), member('u2')])]);

		connection.send({ type: 'member.left', channelId: 'c1', userId: 'u1' });
		await flush();

		expect(live.channels?.[0].members.map((m) => m.id)).toEqual(['u2']);
	});

	it('updates the status of a member in the channel, and no one else', async () => {
		const connection = await connectWith([channel('c1', [member('u1'), member('u2')])]);

		connection.send(
			{ type: 'member.updated', channelId: 'c1', member: { ...member('u2'), muted: true } },
			{ type: 'member.updated', channelId: 'c1', member: { ...member('u3'), streaming: true } }
		);
		await flush();

		expect(live.channels?.[0].members).toEqual([member('u1'), { ...member('u2'), muted: true }]);
	});

	it('ignores events for channels it does not know', async () => {
		const connection = await connectWith([channel('c1', [member('u1')])]);

		connection.send(
			{ type: 'channel.updated', channelId: 'nope', name: 'x' },
			{ type: 'channel.deleted', channelId: 'nope' },
			{ type: 'member.joined', channelId: 'nope', member: member('u2') },
			{ type: 'member.left', channelId: 'nope', userId: 'u1' },
			{ type: 'member.updated', channelId: 'nope', member: { ...member('u1'), muted: true } }
		);
		await flush();

		expect(live.channels).toEqual([channel('c1', [member('u1')])]);
	});

	it('ignores changes that arrive before the snapshot', async () => {
		const connection = await connect();

		connection.send(
			{ type: 'channel.created', channel: channel('early') },
			snapshot([channel('c1')])
		);
		await flush();

		expect(live.channels?.map((c) => c.id)).toEqual(['c1']);
	});

	it('replaces the channels with each new snapshot', async () => {
		const connection = await connectWith([channel('c1')]);

		connection.send(snapshot([channel('c2'), channel('c3')]));
		await flush();

		expect(live.channels?.map((c) => c.id)).toEqual(['c2', 'c3']);
	});

	it('reports a config change', async () => {
		const connection = await connectWith([]);

		connection.send({
			type: 'config.updated',
			config: { guildId: 'g1', enabled: false }
		});
		await flush();

		expect(onConfigChange).toHaveBeenCalledOnce();
	});

	it('does nothing on a heartbeat', async () => {
		const connection = await connectWith([channel('c1')]);

		connection.send({ type: 'heartbeat' });
		await flush();

		expect(live.channels).toEqual([channel('c1')]);
		expect(live.status).toBe('live');
		expect(onConfigChange).not.toHaveBeenCalled();
	});
});

describe('reconnecting', () => {
	it('reconnects after the server closes the stream, then reloads the config', async () => {
		const first = await connect();
		first.send(snapshot([channel('c1')]));
		await flush();

		first.end();
		await flush();
		expect(live.status).toBe('reconnecting');
		// what we had stays on screen while we reconnect
		expect(live.channels).toEqual([channel('c1')]);

		await vi.advanceTimersByTimeAsync(999);
		expect(connections).toHaveLength(1);
		await vi.advanceTimersByTimeAsync(1);
		expect(connections).toHaveLength(2);

		latest().send(snapshot([channel('c2')]));
		await flush();

		expect(live.status).toBe('live');
		expect(live.channels).toEqual([channel('c2')]);
		// the config may have changed while we were away
		expect(onConfigChange).toHaveBeenCalledOnce();
	});

	it('keeps saying connecting until the first snapshot arrives', async () => {
		const connection = await connect();

		connection.fail(new Error('SSE failed: 502 Bad Gateway'));
		await flush();

		expect(live.status).toBe('connecting');
	});

	it('backs off exponentially, up to 30 seconds', async () => {
		await connect();
		const delays: number[] = [];

		for (let i = 0; i < 7; i++) {
			const before = connections.length;
			latest().fail(new Error('SSE failed: 500 Internal Server Error'));
			await flush();

			let waited = 0;
			while (connections.length === before) {
				await vi.advanceTimersByTimeAsync(250);
				waited += 250;
			}
			delays.push(waited);
		}

		expect(delays).toEqual([1_000, 2_000, 4_000, 8_000, 16_000, 30_000, 30_000]);
	});

	it('adds up to 20% jitter to the backoff', async () => {
		vi.mocked(Math.random).mockReturnValue(0.999);
		const connection = await connect();

		connection.fail(new Error('network down'));
		await flush();

		await vi.advanceTimersByTimeAsync(1_150);
		expect(connections).toHaveLength(1);
		await vi.advanceTimersByTimeAsync(100);
		expect(connections).toHaveLength(2);
	});

	it('starts the backoff over after a successful snapshot', async () => {
		await connect();
		latest().fail(new Error('down'));
		await vi.advanceTimersByTimeAsync(1_000);
		latest().fail(new Error('down'));
		await vi.advanceTimersByTimeAsync(2_000);
		expect(connections).toHaveLength(3);

		latest().send(snapshot([]));
		await flush();
		latest().end();
		await vi.advanceTimersByTimeAsync(1_000);

		expect(connections).toHaveLength(4);
	});

	it('retries when the request itself throws', async () => {
		streamTempVoiceEvents.mockRejectedValueOnce(new TypeError('Failed to fetch'));
		disconnect = live.connect('g1');
		await flush();
		expect(connections).toHaveLength(0);

		await vi.advanceTimersByTimeAsync(1_000);

		expect(connections).toHaveLength(1);
	});

	it.each([401, 403, 404])('gives up on a %i', async (status) => {
		const connection = await connect();

		connection.fail(new Error(`SSE failed: ${status} Nope`));
		await flush();
		await vi.advanceTimersByTimeAsync(60_000);

		expect(live.status).toBe('offline');
		expect(connections).toHaveLength(1);
	});

	it.each([400, 429, 500, 503])('keeps retrying on a %i', async (status) => {
		const connection = await connect();

		connection.fail(new Error(`SSE failed: ${status} Nope`));
		await vi.advanceTimersByTimeAsync(1_000);

		expect(live.status).toBe('connecting');
		expect(connections).toHaveLength(2);
	});

	it('drops a connection that has been quiet for too long', async () => {
		const connection = await connect();
		connection.send(snapshot([]));
		await flush();

		// heartbeats keep it alive
		for (let i = 0; i < 6; i++) {
			await vi.advanceTimersByTimeAsync(20_000);
			connection.send({ type: 'heartbeat' });
		}
		await flush();
		expect(connection.signal.aborted).toBe(false);

		// the watchdog checks every 5s for more than 45s of silence
		await vi.advanceTimersByTimeAsync(50_000);
		expect(connection.signal.aborted).toBe(true);
		expect(live.status).toBe('reconnecting');

		await vi.advanceTimersByTimeAsync(1_000);
		expect(connections).toHaveLength(2);
	});
});

describe('disconnecting', () => {
	it('aborts the stream and stops reconnecting', async () => {
		const connection = await connect();
		connection.send(snapshot([channel('c1')]));
		await flush();

		disconnect?.();
		await vi.advanceTimersByTimeAsync(60_000);

		expect(connection.signal.aborted).toBe(true);
		expect(connections).toHaveLength(1);
		expect(live.status).toBe('live');
	});

	it('stops waiting out a backoff', async () => {
		const connection = await connect();
		connection.fail(new Error('down'));
		await flush();

		disconnect?.();
		await vi.advanceTimersByTimeAsync(60_000);

		expect(connections).toHaveLength(1);
	});

	it('ignores events that arrive after disconnecting', async () => {
		const connection = await connect();
		connection.send(snapshot([channel('c1')]));
		await flush();

		disconnect?.();
		connection.send({ type: 'channel.deleted', channelId: 'c1' });
		await flush();

		expect(live.channels).toEqual([channel('c1')]);
	});
});
