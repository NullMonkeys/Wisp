import { describe, expect, it } from 'vitest';
import { failureStatus } from './status.ts';

describe('failureStatus', () => {
	it('is the HTTP status of the failed response, body or not', () => {
		expect(failureStatus({ response: new Response(null, { status: 404 }) })).toBe(404);
		expect(failureStatus({ response: new Response('{}', { status: 403 }) })).toBe(403);
	});

	it('is a bad gateway when there was no response', () => {
		expect(failureStatus({})).toBe(502);
	});

	it('is a bad gateway when the response was not an error', () => {
		expect(failureStatus({ response: new Response(null, { status: 200 }) })).toBe(502);
	});
});
