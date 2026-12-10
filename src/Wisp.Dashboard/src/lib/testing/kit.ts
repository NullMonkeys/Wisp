import { isHttpError, isRedirect, type HttpError, type Redirect } from '@sveltejs/kit';

async function thrown(fn: () => unknown) {
	try {
		await fn();
	} catch (e) {
		return e;
	}
	throw new Error('expected it to throw');
}

/** runs a load function and returns the `redirect(...)` it throws */
export async function redirectOf(fn: () => unknown): Promise<Redirect> {
	const e = await thrown(fn);
	if (isRedirect(e)) return e;
	throw e;
}

/** runs a load function and returns the `error(...)` it throws */
export async function httpErrorOf(fn: () => unknown): Promise<HttpError> {
	const e = await thrown(fn);
	if (isHttpError(e)) return e;
	throw e;
}

/** a load event with only the parts a test needs; the rest throws if a load reaches for it */
export function loadEvent<T>(event: Record<string, unknown>): T {
	return new Proxy(event, {
		get(target, key) {
			if (key in target || typeof key === 'symbol' || key === 'then') return target[key as string];
			throw new Error(`the test didn't provide event.${key}`);
		}
	}) as T;
}
