import type { PageLoad } from './$types';

import { getGuildChannels, getTempVoiceConfig } from '#lib/api/v1/sdk.gen.ts';
import { failureStatus } from '#lib/api/status.ts';
import { error } from '@sveltejs/kit';

export const load: PageLoad = async ({ fetch, params, depends }) => {
	depends('app:temp-voice');

	const [config, channels] = await Promise.all([
		getTempVoiceConfig({ fetch, path: { id: params.id } }),
		getGuildChannels({ fetch, path: { id: params.id } })
	]);

	if (!config.data) error(failureStatus(config), "Couldn't load Temp Voice settings");

	return {
		config: config.data,
		// only used to show the hub's current name; the page still works without it
		channels: channels.data ?? null
	};
};
