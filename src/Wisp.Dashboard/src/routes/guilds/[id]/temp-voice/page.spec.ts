import { beforeEach, describe, expect, it, vi } from 'vitest';
import { httpErrorOf, loadEvent } from '#lib/testing/kit.ts';

const { getGuildChannels, getTempVoiceConfig } = vi.hoisted(() => ({
	getGuildChannels: vi.fn(),
	getTempVoiceConfig: vi.fn()
}));
vi.mock('#lib/api/v1/sdk.gen.ts', () => ({ getGuildChannels, getTempVoiceConfig }));

const { load } = await import('./+page');

type Event = Parameters<typeof load>[0];

const config = {
	enabled: true,
	channelId: 'hub',
	categoryId: 'cat',
	updatedAt: '2026-12-01T00:00:00Z'
};
const channels = {
	total: 2,
	categories: [{ id: 'cat', name: 'Temp Voice', type: 'CategoryChannel' }],
	voice: [{ id: 'hub', name: '[+] Create channel', type: 'VoiceGuildChannel' }],
	text: [],
	announcement: [],
	stage: [],
	forum: [],
	media: []
};

describe('temp voice page load', () => {
	const fetch = vi.fn<typeof globalThis.fetch>();
	const depends = vi.fn();
	const event = () => loadEvent<Event>({ fetch, depends, params: { id: 'g1' } });

	beforeEach(() => {
		depends.mockReset();
		getTempVoiceConfig.mockReset();
		getGuildChannels.mockReset();
		getTempVoiceConfig.mockResolvedValue({ data: config });
		getGuildChannels.mockResolvedValue({ data: channels });
	});

	it('loads the config and the channels of the guild', async () => {
		const result = await load(event());

		expect(getTempVoiceConfig).toHaveBeenCalledWith({ fetch, path: { id: 'g1' } });
		expect(getGuildChannels).toHaveBeenCalledWith({ fetch, path: { id: 'g1' } });
		expect(result).toEqual({ config, channels });
	});

	it('can be reloaded with invalidate("app:temp-voice")', async () => {
		await load(event());

		expect(depends).toHaveBeenCalledWith('app:temp-voice');
	});

	it('still loads without the channel list', async () => {
		getGuildChannels.mockResolvedValue({ data: undefined, error: { status: 500 } });

		const result = await load(event());

		expect(result).toEqual({ config, channels: null });
	});

	it('fails with the status of the API when the config can’t be loaded', async () => {
		getTempVoiceConfig.mockResolvedValue({
			data: undefined,
			error: { status: 403 },
			response: new Response(null, { status: 403 })
		});

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(403);
		expect(error.body.message).toBe("Couldn't load Temp Voice settings");
	});

	it('fails with a bad gateway when the API is unreachable', async () => {
		getTempVoiceConfig.mockResolvedValue({ data: undefined, error: undefined });

		const error = await httpErrorOf(() => load(event()));

		expect(error.status).toBe(502);
	});
});
