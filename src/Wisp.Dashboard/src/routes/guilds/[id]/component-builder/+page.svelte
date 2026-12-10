<script lang="ts">
	import ComingSoon from '#lib/components/guild/coming-soon.svelte';

	import type { PageProps } from './$types';

	import { IconComponents } from '@tabler/icons-svelte';

	let { data, params }: PageProps = $props();
</script>

<svelte:head>
	<title>Component Builder | {data.guild.name} | Wisp</title>
</svelte:head>

<ComingSoon
	guildId={params.id}
	title="Component Builder"
	description="Build messages with buttons and menus, and post them through Wisp."
	icon={IconComponents}
/>
