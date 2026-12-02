import { describe, expect, it } from 'vitest';
import { authErrorToast, inviteUrl, loginUrl } from './auth.ts';

describe('loginUrl', () => {
	it('has no return URL for the home page', () => {
		expect(loginUrl()).toBe('/api/v1/auth/login');
		expect(loginUrl('/')).toBe('/api/v1/auth/login');
	});

	it('encodes the return URL', () => {
		expect(loginUrl('/guilds?tab=voice')).toBe(
			'/api/v1/auth/login?returnUrl=%2Fguilds%3Ftab%3Dvoice'
		);
	});
});

describe('inviteUrl', () => {
	it('preselects the server', () => {
		expect(inviteUrl('123')).toBe('/api/v1/auth/invite?guildId=123');
	});
});

describe('authErrorToast', () => {
	const at = (query: string) => authErrorToast(new URL(`https://wisp.test/${query}`));

	it('is nothing without an error', () => {
		expect(at('')).toBeUndefined();
	});

	it('says a cancelled login was cancelled', () => {
		expect(at('?auth_error=access_denied')).toEqual({ type: 'info', title: 'Login cancelled' });
	});

	it('treats anything else as a failed login', () => {
		expect(at('?auth_error=login_failed')?.type).toBe('error');
		expect(at('?auth_error=something_new')?.type).toBe('error');
	});
});
