<script lang="ts">
	import * as Sidebar from '#lib/components/ui/sidebar/index.ts';

	import GuildSidebar from '#lib/components/layout/sidebar/guild-sidebar.svelte';

	import type { LayoutProps } from './$types';

	let { children, data }: LayoutProps = $props();
</script>

<Sidebar.Provider>
	<GuildSidebar user={data.user} guild={data.guild} guilds={data.guilds} />
	<Sidebar.Inset>
		<main>
			{@render children?.()}
		</main>
	</Sidebar.Inset>
</Sidebar.Provider>
