import { goto } from '$app/navigation';
import { resolve } from '$app/paths';
import { redirect } from '@sveltejs/kit';
import { logout, type GetCurrentUserResponse } from './api/v1';

export const loginUrl = (returnUrl = '/') =>
	returnUrl === '/'
		? '/api/v1/auth/login'
		: `/api/v1/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`;

/**
 * Call at the top of a `load` for pages that need a logged-in user.
 * Redirects to Discord login (returning to the current page), or back home if login just failed.
 */
export async function requireUser({
	parent,
	url
}: {
	parent: () => Promise<{ user?: GetCurrentUserResponse }>;
	url: URL;
}): Promise<GetCurrentUserResponse> {
	const { user } = await parent();
	if (!user) {
		const authError = url.searchParams.get('auth_error');
		redirect(
			307,
			authError ? `/?auth_error=${encodeURIComponent(authError)}` : loginUrl(url.pathname)
		);
	}
	return user;
}

type AuthErrorToast = { type: 'info' | 'error'; title: string; description?: string };

export function authErrorToast(url: URL): AuthErrorToast | undefined {
	switch (url.searchParams.get('auth_error')) {
		case null:
			return undefined;
		case 'access_denied':
			return { type: 'info', title: 'Login cancelled' };
		default:
			return {
				type: 'error',
				title: "Couldn't log in",
				description: "The login with Discord didn't go through. Try again."
			};
	}
}

export const inviteUrl = (guildId: string) => `/api/v1/guilds/${guildId}/invite`;

export async function logOut() {
	await logout();
	await goto(resolve('/(site)'), { refreshAll: true });
}
