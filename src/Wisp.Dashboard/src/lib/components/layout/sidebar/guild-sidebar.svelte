<script lang="ts">
	import * as Sidebar from '#lib/components/ui/sidebar/index.ts';

	import GuildSidebarHeader from './guild-sidebar-header.svelte';
	import GuildSidebarFooter from './guild-sidebar-footer.svelte';
	import GuildSidebarNav from './guild-sidebar-nav.svelte';

	import { afterNavigate } from '$app/navigation';
	import { page } from '$app/state';

	import type {
		GetCurrentUserResponse,
		GetGuildResponse,
		UserGuildDto
	} from '#lib/api/v1/types.gen.ts';

	let {
		user,
		guild,
		guilds
	}: { user: GetCurrentUserResponse; guild: GetGuildResponse; guilds: UserGuildDto[] } = $props();

	const sidebar = Sidebar.useSidebar();

	afterNavigate(() => sidebar.setOpenMobile(false));
</script>

<Sidebar.Root variant="inset" collapsible="icon">
	<GuildSidebarHeader {guild} {guilds} />
	<Sidebar.Content>
		<GuildSidebarNav guildId={page.params.id ?? ''} />
	</Sidebar.Content>
	<GuildSidebarFooter {user} />
</Sidebar.Root>
