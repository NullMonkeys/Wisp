import { preferences } from '#lib/preferences.svelte.ts';

export const shortcuts = {
	home: { keys: ['G', 'H'], label: 'Go home' },
	dashboard: { keys: ['G', 'D'], label: 'Open your servers' },
	theme: { keys: ['⇧', 'T'], aria: 'Shift+T', label: 'Switch light and dark' },
	logOut: { keys: ['⇧', 'Q'], aria: 'Shift+Q', label: 'Log out' }
} as const;

export type Shortcut = (typeof shortcuts)[keyof typeof shortcuts];

export const keyshortcuts = (shortcut: Shortcut & { aria: string }) =>
	preferences.shortcuts ? shortcut.aria : undefined;
