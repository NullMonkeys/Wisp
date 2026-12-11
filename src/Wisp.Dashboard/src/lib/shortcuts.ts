export const shortcuts = {
	home: { keys: ['G', 'H'] },
	dashboard: { keys: ['G', 'D'] },
	theme: { keys: ['⇧', 'T'], aria: 'Shift+T' },
	logOut: { keys: ['⇧', 'Q'], aria: 'Shift+Q' }
} as const;

export type Shortcut = (typeof shortcuts)[keyof typeof shortcuts];
