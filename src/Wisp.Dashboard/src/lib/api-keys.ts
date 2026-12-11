import type { ApiKeyDto, ProblemDetails } from './api/v1/types.gen.ts';

export const NAME_MAX_LENGTH = 64;

export const API_REFERENCE_URL = '/api/reference';

export const expiryOptions = [
	{ value: '30', label: '30 days' },
	{ value: '90', label: '90 days' },
	{ value: '365', label: '1 year' },
	{ value: 'never', label: 'No expiration' }
] as const;

export type Expiry = (typeof expiryOptions)[number]['value'];

export const DEFAULT_EXPIRY: Expiry = '90';

export function expiresInDays(expiry: Expiry): number | null {
	return expiry === 'never' ? null : Number(expiry);
}

export function isExpired(key: Pick<ApiKeyDto, 'expiresAt'>, now = Date.now()) {
	return key.expiresAt !== null && Date.parse(key.expiresAt) <= now;
}

export function activeCount(keys: readonly Pick<ApiKeyDto, 'expiresAt'>[], now = Date.now()) {
	return keys.filter((k) => !isExpired(k, now)).length;
}

export function nameError(problem: ProblemDetails | undefined) {
	return problem?.errors?.find((e) => e.name?.toLowerCase() === 'name')?.reason ?? undefined;
}

const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' });

export function formatDate(iso: string) {
	return dateFormat.format(new Date(iso));
}

const relativeFormat = new Intl.RelativeTimeFormat(undefined, { numeric: 'auto' });

const units: [Intl.RelativeTimeFormatUnit, number][] = [
	['year', 365 * 24 * 60 * 60 * 1000],
	['month', 30 * 24 * 60 * 60 * 1000],
	['week', 7 * 24 * 60 * 60 * 1000],
	['day', 24 * 60 * 60 * 1000],
	['hour', 60 * 60 * 1000],
	['minute', 60 * 1000]
];

export function formatRelative(iso: string, now = Date.now()) {
	const diff = Date.parse(iso) - now;
	for (const [unit, size] of units) {
		if (Math.abs(diff) >= size) return relativeFormat.format(Math.round(diff / size), unit);
	}
	return 'just now';
}
