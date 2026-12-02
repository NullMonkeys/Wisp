import { goto } from '$app/navigation';
import { resolve } from '$app/paths';
import { toggleMode } from 'mode-watcher';
import { logout } from '#lib/api/v1/sdk.gen.ts';

type Shortcut = {
	code: string;
	shift?: boolean;
	keys: string;
	auth?: boolean;
	run: () => unknown;
};

export async function signOut() {
	await logout();
	await goto(resolve('/(site)'), { invalidateAll: true });
}

export const shortcuts = {
	dashboard: { code: 'KeyG', keys: 'G', auth: true, run: () => goto(resolve('/(site)/guilds')) },
	theme: { code: 'KeyT', keys: 'T', run: toggleMode },
	logout: { code: 'KeyQ', shift: true, keys: '⇧Q', auth: true, run: signOut }
} satisfies Record<string, Shortcut>;

function isTyping(target: EventTarget | null) {
	return (
		target instanceof HTMLElement &&
		(target.isContentEditable || ['INPUT', 'TEXTAREA', 'SELECT'].includes(target.tagName))
	);
}

export function handleShortcut(event: KeyboardEvent, loggedIn: boolean) {
	if (event.defaultPrevented || event.repeat || event.ctrlKey || event.metaKey || event.altKey)
		return;
	if (isTyping(event.target)) return;

	const shortcut = Object.values<Shortcut>(shortcuts).find(
		(s) => s.code === event.code && !!s.shift === event.shiftKey
	);
	if (!shortcut || (shortcut.auth && !loggedIn)) return;

	event.preventDefault();
	shortcut.run();
}
