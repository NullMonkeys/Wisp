<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import * as Empty from '#lib/components/ui/empty/index.ts';
	import { Badge } from '#lib/components/ui/badge/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';

	import { IconArrowLeft, IconHourglass } from '@tabler/icons-svelte';
	import { resolve } from '$app/paths';

	let {
		guildId,
		title,
		description,
		icon: FeatureIcon
	}: {
		guildId: string;
		title: string;
		/** one line on what the feature will do */
		description: string;
		icon: typeof IconHourglass;
	} = $props();
</script>

<div class="mx-auto flex w-full max-w-5xl flex-col gap-4 p-4">
	<header class="flex items-center gap-3">
		<span class="grid size-10 shrink-0 place-items-center rounded-lg bg-muted">
			<FeatureIcon class="size-5" />
		</span>
		<div class="flex min-w-0 flex-1 flex-col">
			<h1 class="flex items-center gap-2 text-base font-semibold">
				{title}
				<Badge variant="secondary">Coming soon</Badge>
			</h1>
			<p class="text-xs text-muted-foreground">{description}</p>
		</div>
	</header>

	<Card.Root>
		<Empty.Root class="py-14">
			<Empty.Header>
				<Empty.Media variant="icon" class="rounded-full">
					<IconHourglass class="text-muted-foreground" />
				</Empty.Media>
				<Empty.Title>{title} is on its way</Empty.Title>
				<Empty.Description>We’re still building this. Check back soon.</Empty.Description>
			</Empty.Header>
			<Empty.Content>
				<Button variant="outline" href={resolve('/guilds/[id]', { id: guildId })}>
					<IconArrowLeft data-icon="inline-start" />
					Back to overview
				</Button>
			</Empty.Content>
		</Empty.Root>
	</Card.Root>
</div>
