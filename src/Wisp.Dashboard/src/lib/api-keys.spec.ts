import { describe, expect, it } from 'vitest';
import { activeCount, expiresInDays, formatRelative, isExpired, nameError } from './api-keys.ts';

const now = Date.parse('2026-12-11T12:00:00Z');

describe('expiresInDays', () => {
	it('turns a choice into days, or null for keys that never expire', () => {
		expect(expiresInDays('30')).toBe(30);
		expect(expiresInDays('365')).toBe(365);
		expect(expiresInDays('never')).toBeNull();
	});
});

describe('isExpired', () => {
	it('is expired once the expiry has passed', () => {
		expect(isExpired({ expiresAt: '2026-12-11T11:59:59Z' }, now)).toBe(true);
		expect(isExpired({ expiresAt: '2026-12-11T12:00:00Z' }, now)).toBe(true);
	});

	it('is not expired before then, or without an expiry', () => {
		expect(isExpired({ expiresAt: '2026-12-12T00:00:00Z' }, now)).toBe(false);
		expect(isExpired({ expiresAt: null }, now)).toBe(false);
	});
});

describe('activeCount', () => {
	it('counts the keys that still work, like the API’s limit does', () => {
		const keys = [
			{ expiresAt: null },
			{ expiresAt: '2027-01-01T00:00:00Z' },
			{ expiresAt: '2026-01-01T00:00:00Z' }
		];
		expect(activeCount(keys, now)).toBe(2);
	});
});

describe('nameError', () => {
	it('finds the reason the name was rejected', () => {
		expect(nameError({ errors: [{ name: 'name', reason: 'Give the key a name.' }] })).toBe(
			'Give the key a name.'
		);
	});

	it('is undefined when the name was fine', () => {
		expect(nameError({ errors: [{ name: 'expiresInDays', reason: 'Nope' }] })).toBeUndefined();
		expect(nameError({ detail: 'Too many keys' })).toBeUndefined();
		expect(nameError(undefined)).toBeUndefined();
	});
});

describe('formatRelative', () => {
	it('says how long ago, in the biggest unit that fits', () => {
		expect(formatRelative('2026-12-11T11:59:30Z', now)).toBe('just now');
		expect(formatRelative('2026-12-11T11:55:00Z', now)).toMatch(/5 minutes ago/);
		expect(formatRelative('2026-12-11T09:00:00Z', now)).toMatch(/3 hours ago/);
		expect(formatRelative('2026-12-10T12:00:00Z', now)).toMatch(/yesterday|1 day ago/);
	});
});
