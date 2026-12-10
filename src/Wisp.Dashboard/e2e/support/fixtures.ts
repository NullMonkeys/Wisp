import { test as base, expect } from '@playwright/test';
import { MockApi } from './mock-api';

/**
 * Every test gets a fresh fake API, installed before the page loads anything, whether or not the
 * test uses `api`, so nothing ever reaches a real API that happens to run on the same machine.
 */
export const test = base.extend<{ api: MockApi }>({
	api: [
		async ({ page }, use) => {
			const api = new MockApi(page);
			await api.install();
			await use(api);
		},
		{ auto: true }
	]
});

export { expect };
