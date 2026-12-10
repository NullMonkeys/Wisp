<script lang="ts">
	import * as Avatar from '#lib/components/ui/avatar/index.ts';

	import { guildAcronym } from '#lib/discord.ts';

	let {
		guild,
		size = 'default'
	}: {
		guild: { name?: string; iconUrl?: string | null };
		size?: 'sm' | 'default' | 'lg';
	} = $props();
</script>

<Avatar.Root {size}>
	<Avatar.Image src={guild.iconUrl} alt="" />
	<Avatar.Fallback>{guildAcronym(guild.name ?? '')}</Avatar.Fallback>
</Avatar.Root>
