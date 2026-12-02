import { describe, expect, it } from 'vitest';
import { guildAcronym, guildIconUrl, userAvatarUrl } from './discord.ts';

describe('userAvatarUrl', () => {
	it('uses the avatar hash', () => {
		expect(userAvatarUrl('123', 'abc')).toBe(
			'https://cdn.discordapp.com/avatars/123/abc.png?size=64'
		);
	});

	it('uses a gif for animated avatars', () => {
		expect(userAvatarUrl('123', 'a_abc', 128)).toBe(
			'https://cdn.discordapp.com/avatars/123/a_abc.gif?size=128'
		);
	});

	it('falls back to the default avatar picked from the snowflake', () => {
		// (80351110224678912 >> 22) % 6 = 5
		expect(userAvatarUrl('80351110224678912', null)).toBe(
			'https://cdn.discordapp.com/embed/avatars/5.png'
		);
	});
});

describe('guildIconUrl', () => {
	it('uses the icon hash, as a gif when animated', () => {
		expect(guildIconUrl('1', 'abc')).toBe('https://cdn.discordapp.com/icons/1/abc.png?size=96');
		expect(guildIconUrl('1', 'a_abc')).toBe('https://cdn.discordapp.com/icons/1/a_abc.gif?size=96');
	});

	it('is nothing without an icon', () => {
		expect(guildIconUrl('1', null)).toBeUndefined();
	});
});

describe('guildAcronym', () => {
	it.each([
		['Late Night Voice', 'LNV'],
		['Homelab', 'H'],
		['  Spaced   out  ', 'So'],
		['A Very Long Server Name', 'AVL']
	])('turns %j into %j', (name, acronym) => {
		expect(guildAcronym(name)).toBe(acronym);
	});
});
