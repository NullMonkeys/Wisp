import { beforeEach, describe, expect, it, vi } from 'vitest';
import { redirectOf } from './testing/kit';

const { goto, logout } = vi.hoisted(() => ({
	goto: vi.fn(),
	logout: vi.fn()
}));

vi.mock('$app/navigation', () => ({ goto }));
vi.mock('$app/paths', () => ({ resolve: (route: string) => (route === '/(site)' ? '/' : route) }));
vi.mock('./api/v1', () => ({ logout }));

const { authErrorToast, inviteUrl, logOut, loginUrl, requireUser } = await import('./auth');

const user = { id: '1', username: 'alex', globalName: 'Alex', avatarUrl: 'https://cdn/a.png' };

describe('loginUrl', () => {
	it('leaves out returnUrl for the home page', () => {
		expect(loginUrl()).toBe('/api/v1/auth/login');
		expect(loginUrl('/')).toBe('/api/v1/auth/login');
	});

	it('encodes the page to come back to', () => {
		expect(loginUrl('/guilds/1?tab=a&b=c')).toBe(
			'/api/v1/auth/login?returnUrl=%2Fguilds%2F1%3Ftab%3Da%26b%3Dc'
		);
	});
});

describe('inviteUrl', () => {
	it('points at the invite endpoint of the guild', () => {
		expect(inviteUrl('123')).toBe('/api/v1/guilds/123/invite');
	});
});

describe('authErrorToast', () => {
	const at = (search: string) => new URL(`https://wisp.test/${search}`);

	it('returns nothing without an auth error', () => {
		expect(authErrorToast(at(''))).toBeUndefined();
		expect(authErrorToast(at('?other=1'))).toBeUndefined();
	});

	it('treats a denied login as a cancellation', () => {
		expect(authErrorToast(at('?auth_error=access_denied'))).toEqual({
			type: 'info',
			title: 'Login cancelled'
		});
	});

	it('reports any other auth error as a failed login', () => {
		expect(authErrorToast(at('?auth_error=server_error'))).toEqual({
			type: 'error',
			title: "Couldn't log in",
			description: "The login with Discord didn't go through. Try again."
		});
		expect(authErrorToast(at('?auth_error='))).toMatchObject({ type: 'error' });
	});
});

describe('requireUser', () => {
	it('returns the user from the parent layout', async () => {
		const result = await requireUser({
			parent: () => Promise.resolve({ user }),
			url: new URL('https://wisp.test/guilds')
		});

		expect(result).toBe(user);
	});

	it('sends a logged-out visitor to login, returning to the same page', async () => {
		const redirect = await redirectOf(() =>
			requireUser({
				parent: () => Promise.resolve({ user: undefined }),
				url: new URL('https://wisp.test/guilds/42/temp-voice')
			})
		);

		expect(redirect.status).toBe(307);
		expect(redirect.location).toBe('/api/v1/auth/login?returnUrl=%2Fguilds%2F42%2Ftemp-voice');
	});

	it('sends the visitor home with the error when a login just failed', async () => {
		const redirect = await redirectOf(() =>
			requireUser({
				parent: () => Promise.resolve({}),
				url: new URL('https://wisp.test/guilds?auth_error=access_denied')
			})
		);

		expect(redirect.status).toBe(307);
		expect(redirect.location).toBe('/?auth_error=access_denied');
	});
});

describe('logOut', () => {
	beforeEach(() => {
		goto.mockReset();
		logout.mockReset();
	});

	it('logs out, then reloads everything on the home page', async () => {
		const calls: string[] = [];
		logout.mockImplementation(() => {
			calls.push('logout');
			return Promise.resolve({});
		});
		goto.mockImplementation(() => {
			calls.push('goto');
			return Promise.resolve();
		});

		await logOut();

		expect(calls).toEqual(['logout', 'goto']);
		expect(goto).toHaveBeenCalledWith('/', { refreshAll: true });
	});
});
