import { defineConfig } from '@hey-api/openapi-ts';

export default defineConfig({
	input: 'http://localhost:8080/api/openapi/v1.json',
	output: 'src/lib/api/v1',
	plugins: ['@hey-api/client-fetch', '@hey-api/sdk']
});
