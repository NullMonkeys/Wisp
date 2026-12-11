const SHORTCUTS_KEY = 'wisp-shortcuts';

class Preferences {
	#shortcuts = $state(
		typeof localStorage === 'undefined' || localStorage.getItem(SHORTCUTS_KEY) !== 'off'
	);

	get shortcuts() {
		return this.#shortcuts;
	}

	set shortcuts(on: boolean) {
		this.#shortcuts = on;
		if (on) localStorage.removeItem(SHORTCUTS_KEY);
		else localStorage.setItem(SHORTCUTS_KEY, 'off');
	}
}

export const preferences = new Preferences();
