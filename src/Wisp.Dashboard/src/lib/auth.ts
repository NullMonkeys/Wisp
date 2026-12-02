export const loginUrl = (returnUrl = '/') =>
	returnUrl === '/'
		? '/api/v1/auth/login'
		: `/api/v1/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`;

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

export const inviteUrl = (guildId: string) => `/api/v1/auth/invite?guildId=${guildId}`;
