import { describe, expect, it } from 'vitest';
import type { RoleDto } from '#lib/api/v1/types.gen.ts';
import { giveable, roleColor, sameRoles, saveErrors } from './join-roles.ts';

const role = (id: string, position: number, overrides: Partial<RoleDto> = {}): RoleDto => ({
	id,
	name: id,
	color: 0,
	position,
	hoist: false,
	managed: false,
	mentionable: false,
	...overrides
});

describe('giveable', () => {
	const wisp = role('wisp', 10, { managed: true });

	it('allows roles below Wisp’s highest role', () => {
		expect(giveable(role('member', 3), wisp)).toBe('yes');
	});

	it('refuses roles at or above Wisp’s highest role', () => {
		expect(giveable(role('admin', 20), wisp)).toBe('above-wisp');
		expect(giveable(role('same', 10), wisp)).toBe('above-wisp');
	});

	it('refuses roles managed by an integration, wherever they are', () => {
		expect(giveable(role('booster', 1, { managed: true }), wisp)).toBe('managed');
	});

	it('leaves the hierarchy to the API when Wisp’s role is unknown', () => {
		expect(giveable(role('admin', 20), null)).toBe('yes');
	});
});

describe('roleColor', () => {
	it('turns Discord’s color into hex', () => {
		expect(roleColor(0x3498db)).toBe('#3498db');
		expect(roleColor(0x0000ff)).toBe('#0000ff');
	});

	it('has no color for roles without one', () => {
		expect(roleColor(0)).toBeNull();
	});
});

describe('sameRoles', () => {
	it('ignores order', () => {
		expect(sameRoles(['a', 'b'], ['b', 'a'])).toBe(true);
		expect(sameRoles(['a'], ['a', 'b'])).toBe(false);
		expect(sameRoles(['a', 'c'], ['a', 'b'])).toBe(false);
	});
});

describe('saveErrors', () => {
	const roles = [role('member', 1), role('admin', 20)];

	it('names the role each error is about', () => {
		const problem = {
			errors: [{ name: 'roleIds[1]', reason: 'This role is not below Wisp’s highest role.' }]
		};

		expect(saveErrors(problem, ['member', 'admin'], roles)).toEqual([
			'admin: This role is not below Wisp’s highest role.'
		]);
	});

	it('keeps errors that aren’t about one role as they are', () => {
		const problem = { errors: [{ name: 'roleIds', reason: 'Pick at most 25 roles.' }] };

		expect(saveErrors(problem, ['member'], roles)).toEqual(['Pick at most 25 roles.']);
	});

	it('has nothing to say without errors', () => {
		expect(saveErrors(undefined, [], roles)).toEqual([]);
		expect(saveErrors({ detail: 'Internal server error' }, [], roles)).toEqual([]);
	});
});
