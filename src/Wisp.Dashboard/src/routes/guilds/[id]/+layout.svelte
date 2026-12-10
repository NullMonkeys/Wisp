<script lang="ts">
	import * as Sidebar from '#lib/components/ui/sidebar/index.ts';

	import GuildSidebar from '#lib/components/layout/sidebar/guild-sidebar.svelte';
	import GuildIcon from '#lib/components/layout/sidebar/guild-icon.svelte';

	import type { LayoutProps } from './$types';

	let { children, data }: LayoutProps = $props();
</script>

<Sidebar.Provider>
	<GuildSidebar user={data.user} guild={data.guild} guilds={data.guilds} />
	<Sidebar.Inset>
		<header
			class="sticky top-0 z-10 flex h-12 shrink-0 items-center gap-2 border-b bg-background/80 px-2 backdrop-blur md:rounded-t-xl"
		>
			<Sidebar.Trigger size="icon-lg" />
			<GuildIcon guild={data.guild} size="sm" />
			<span class="truncate text-sm font-medium">{data.guild.name}</span>
		</header>
		<div class="flex flex-1 flex-col">
			{@render children?.()}
		</div>
	</Sidebar.Inset>
</Sidebar.Provider>
