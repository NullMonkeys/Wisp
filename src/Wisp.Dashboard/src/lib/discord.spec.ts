import { describe, expect, it } from 'vitest';
import { guildAcronym } from './discord';

describe('guildAcronym', () => {
	it('takes the first letter of each word', () => {
		expect(guildAcronym('Night Owls')).toBe('NO');
	});

	it('keeps at most three letters', () => {
		expect(guildAcronym('The Very Long Server Name')).toBe('TVL');
	});

	it('keeps the original case and symbols', () => {
		expect(guildAcronym('wisp & friends')).toBe('w&f');
	});

	it('treats runs of whitespace as one separator', () => {
		expect(guildAcronym('a \t b\n c')).toBe('abc');
	});

	it('returns a single letter for a one-word name', () => {
		expect(guildAcronym('Wisp')).toBe('W');
	});

	it('returns an empty string for an empty name', () => {
		expect(guildAcronym('')).toBe('');
	});
});
