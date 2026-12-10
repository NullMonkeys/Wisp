import type { ProblemDetails, RoleDto } from '#lib/api/v1/types.gen.ts';

export const MAX_JOIN_ROLES = 25;

export type Giveable = 'yes' | 'managed' | 'above-wisp';

export function giveable(role: RoleDto, botRole: RoleDto | null): Giveable {
	if (role.managed) return 'managed';
	if (botRole && role.position >= botRole.position) return 'above-wisp';
	return 'yes';
}

export function roleColor(color: number) {
	return color ? `#${color.toString(16).padStart(6, '0')}` : null;
}

export function sameRoles(a: readonly string[], b: readonly string[]) {
	return a.length === b.length && a.every((id) => b.includes(id));
}

export function saveErrors(
	problem: ProblemDetails | undefined,
	sent: readonly string[],
	roles: readonly RoleDto[]
) {
	return (problem?.errors ?? []).map((e) => {
		const index = Number(/^roleIds\[(\d+)\]$/.exec(e.name ?? '')?.[1]);
		const role = Number.isInteger(index) ? roles.find((r) => r.id === sent[index]) : undefined;
		return role ? `${role.name}: ${e.reason}` : (e.reason ?? 'Invalid role');
	});
}
