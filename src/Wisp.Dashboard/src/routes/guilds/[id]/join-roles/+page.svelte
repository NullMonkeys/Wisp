<script lang="ts">
	import ComingSoon from '#lib/components/guild/coming-soon.svelte';

	import type { PageProps } from './$types';

	import { IconUserPlus } from '@tabler/icons-svelte';

	let { data, params }: PageProps = $props();
</script>

<svelte:head>
	<title>Join Roles | {data.guild.name} | Wisp</title>
</svelte:head>

<ComingSoon
	guildId={params.id}
	title="Join Roles"
	description="Give new members roles automatically when they join."
	icon={IconUserPlus}
/>
