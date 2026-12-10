<script lang="ts">
	import ComingSoon from '#lib/components/guild/coming-soon.svelte';

	import type { PageProps } from './$types';

	import { IconListDetails } from '@tabler/icons-svelte';

	let { data, params }: PageProps = $props();
</script>

<svelte:head>
	<title>Logs | {data.guild.name} | Wisp</title>
</svelte:head>

<ComingSoon
	guildId={params.id}
	title="Logs"
	description="Keep track of what happens in your server."
	icon={IconListDetails}
/>
