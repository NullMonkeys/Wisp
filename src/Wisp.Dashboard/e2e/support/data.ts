import type {
	ApiKeyDto,
	GetCurrentUserResponse,
	GetGuildChannelsResponse,
	GetGuildResponse,
	GetJoinRolesConfigResponse,
	GetTempVoiceConfigResponse,
	GetVersionResponse,
	RoleDto,
	TempChannelInfo,
	UserGuildDto,
	VoiceMember
} from '../../src/lib/api/v1/types.gen';

/** builders for API payloads, with sensible defaults */

export const user = (overrides: Partial<GetCurrentUserResponse> = {}): GetCurrentUserResponse => ({
	id: '100',
	username: 'alex',
	globalName: 'Alex',
	avatarUrl: 'https://cdn.wisp.test/avatars/100.png',
	...overrides
});

export const userGuild = (
	id: string,
	name: string,
	overrides: Partial<UserGuildDto> = {}
): UserGuildDto => ({
	id,
	name,
	iconUrl: null,
	canManage: true,
	botJoined: true,
	...overrides
});

export const version = (overrides: Partial<GetVersionResponse> = {}): GetVersionResponse => ({
	current: '1.4.2',
	latest: '1.4.2',
	updateAvailable: false,
	releaseUrl: 'https://github.com/NullMonkeys/Wisp/releases/tag/v1.4.2',
	...overrides
});

/** a date `days` days before today, as the API's `DateOnly` ("YYYY-MM-DD") */
export function daysAgo(days: number) {
	const date = new Date();
	date.setDate(date.getDate() - days);
	const pad = (n: number) => String(n).padStart(2, '0');
	return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export const guild = (id: string, name: string, overrides: Partial<GetGuildResponse> = {}) =>
	({
		id,
		name,
		ownerId: '100',
		iconUrl: null,
		preferredLocale: 'en-US',
		createdAt: '2021-03-14T12:00:00Z',
		// a week of member counts, oldest first
		memberStats: [120, 121, 121, 125, 130, 128, 131].map((memberCount, i) => ({
			date: daysAgo(6 - i),
			memberCount
		})),
		...overrides
	}) satisfies GetGuildResponse;

export const HUB_ID = '900';
export const CATEGORY_ID = '901';

export const tempVoiceConfig = (
	overrides: Partial<GetTempVoiceConfigResponse> = {}
): GetTempVoiceConfigResponse => ({
	guildId: '1',
	enabled: true,
	channelId: HUB_ID,
	categoryId: CATEGORY_ID,
	// long enough ago that Discord's channel list has caught up
	updatedAt: '2026-01-05T09:00:00Z',
	...overrides
});

export const guildChannels = ({
	hub = '[+] Create channel',
	category = 'Temp Voice'
}: { hub?: string | null; category?: string | null } = {}): GetGuildChannelsResponse => ({
	total: 3,
	categories: category ? [{ id: CATEGORY_ID, name: category, type: 'CategoryChannel' }] : [],
	voice: [
		...(hub
			? [{ id: HUB_ID, name: hub, type: 'VoiceGuildChannel' as const, parentId: CATEGORY_ID }]
			: []),
		{ id: '902', name: 'General', type: 'VoiceGuildChannel' }
	],
	text: [{ id: '903', name: 'general', type: 'TextGuildChannel' }],
	announcement: [],
	stage: [],
	forum: [],
	media: []
});

export const role = (
	id: string,
	name: string,
	position: number,
	overrides: Partial<RoleDto> = {}
): RoleDto => ({
	id,
	name,
	color: 0,
	position,
	hoist: false,
	managed: false,
	mentionable: false,
	...overrides
});

export const WISP_ROLE_ID = '800';

/** a server's roles, highest first like the API sends them; `guildId` is @everyone's id */
export const guildRoles = (guildId: string): RoleDto[] => [
	role('801', 'Admin', 6, { color: 0xe74c3c }),
	role(WISP_ROLE_ID, 'Wisp', 5, { managed: true }),
	role('802', 'Member', 3, { color: 0x3498db }),
	role('803', 'Newcomer', 2, { color: 0x2ecc71 }),
	role('804', 'Server Booster', 1, { managed: true, color: 0xf47fff }),
	role(guildId, '@everyone', 0)
];

export const joinRolesConfig = (
	overrides: Partial<GetJoinRolesConfigResponse> = {}
): GetJoinRolesConfigResponse => ({
	enabled: true,
	roleIds: ['802'],
	botRoleId: WISP_ROLE_ID,
	updatedAt: '2026-01-05T09:00:00Z',
	...overrides
});

export const member = (
	id: string,
	name: string,
	status: Partial<Pick<VoiceMember, 'muted' | 'deafened' | 'streaming'>> = {}
): VoiceMember => ({
	id,
	name,
	avatarUrl: `https://cdn.wisp.test/avatars/${id}.png`,
	muted: false,
	deafened: false,
	streaming: false,
	...status
});

export const tempChannel = (
	id: string,
	name: string,
	members: VoiceMember[],
	{ minutesAgo = 5, ownerId = members[0]?.id ?? '0' } = {}
): TempChannelInfo => ({
	id,
	name,
	ownerId,
	createdAt: new Date(Date.now() - minutesAgo * 60_000).toISOString(),
	members
});

export const apiKey = (
	id: string,
	name: string,
	overrides: Partial<ApiKeyDto> = {}
): ApiKeyDto => ({
	id,
	name,
	prefix: `wisp_${id.padEnd(8, '0').slice(0, 8)}`,
	createdAt: '2026-01-05T09:00:00Z',
	expiresAt: null,
	lastUsedAt: null,
	...overrides
});
