import { defineConfig } from '@hey-api/openapi-ts';

export default defineConfig({
	input: 'http://localhost:8080/api/openapi/v1.json',
	output: 'src/lib/api/v1',
	plugins: [{ name: '@hey-api/client-fetch', baseUrl: false }, '@hey-api/sdk']
});
