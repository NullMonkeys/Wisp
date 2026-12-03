import { test as base, expect, type Page, type Route } from '@playwright/test';
import type { GuildsResponse, JsonUser, UserGuild } from '../src/lib/api/v1/types.gen.ts';

// 1x1 transparent png for discord avatars and server icons
const pixel = Buffer.from(
	'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=',
	'base64'
);

export class FakeApi {
	user: JsonUser | undefined;
	guilds: UserGuild[] = [];
	guildsStatus = 200;
	guildsDelay = 0;
	readonly visits: URL[] = [];

	constructor(private readonly page: Page) {}

	logIn(user: Partial<JsonUser> = {}) {
		this.user = {
			id: '80351110224678912',
			username: 'alice',
			global_name: 'Alice',
			avatar: null,
			...user
		};
		return this.user;
	}

	addGuilds(...guilds: Partial<UserGuild>[]) {
		for (const guild of guilds) {
			this.guilds.push({
				id: String(100000 + this.guilds.length),
				name: `Server ${this.guilds.length + 1}`,
				iconHash: null,
				manageable: true,
				botJoined: false,
				...guild
			});
		}
	}

	visitsTo(path: string) {
		return this.visits.filter((url) => url.pathname === path);
	}

	async install() {
		await this.page.route('https://cdn.discordapp.com/**', (route) =>
			route.fulfill({ contentType: 'image/png', body: pixel })
		);
		await this.page.route('**/api/**', (route) => this.handle(route));
	}

	private async handle(route: Route) {
		const url = new URL(route.request().url());
		this.visits.push(url);

		switch (url.pathname) {
			case '/api/v1/users/@me':
				return this.user ? route.fulfill({ json: this.user }) : route.fulfill({ status: 401 });

			case '/api/v1/users/@me/guilds': {
				if (!this.user) return route.fulfill({ status: 401 });
				await new Promise((resolve) => setTimeout(resolve, this.guildsDelay));
				if (this.guildsStatus !== 200) return route.fulfill({ status: this.guildsStatus });
				const body: GuildsResponse = { total: this.guilds.length, guilds: this.guilds };
				return route.fulfill({ json: body });
			}

			case '/api/v1/auth/logout':
				this.user = undefined;
				return route.fulfill({ status: 204 });

			// real API redirects these to Discord
			// here they are just a page to land on
			case '/api/v1/auth/login':
			case '/api/v1/auth/invite':
				return route.fulfill({ contentType: 'text/html', body: `<h1>${url.pathname}</h1>` });

			default:
				return route.fulfill({ status: 404 });
		}
	}
}

export const test = base.extend<{ api: FakeApi }>({
	api: async ({ page }, use) => {
		const api = new FakeApi(page);
		await api.install();
		await use(api);
	}
});

export { expect } from '@playwright/test';

export async function appIsReady(page: Page) {
	await expect(page.getByRole('banner')).toBeVisible();
}
