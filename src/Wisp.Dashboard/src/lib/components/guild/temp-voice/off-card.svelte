<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	import { IconChevronDown, IconCrown, IconVolume } from '@tabler/icons-svelte';

	let { enabling, onenable }: { enabling: boolean; onenable: () => void } = $props();

	const steps = [
		'Wisp adds a Temp Voice category with a [+] Create channel hub.',
		'A member joins the hub and Wisp moves them into a new channel they own.',
		'When the last person leaves, Wisp deletes the channel.'
	];

	const preview = [
		{ name: 'Alex', color: 'oklch(0.7 0.09 250)', owner: true },
		{ name: 'Mia', color: 'oklch(0.75 0.09 20)', owner: false }
	];
</script>

<Card.Root class="[--card-spacing:--spacing(4)]">
	<Card.Content class="grid items-center gap-6 md:grid-cols-2">
		<div class="flex flex-col gap-4">
			<div class="flex flex-col gap-0.5">
				<h2 class="text-sm font-medium">Temp Voice is off</h2>
				<p class="text-muted-foreground">
					Give members a voice channel whenever they need one, without empty channels piling up.
				</p>
			</div>
			<ol class="flex flex-col gap-2.5">
				{#each steps as step, i (i)}
					<li class="flex gap-2.5">
						<span
							class="grid size-5 shrink-0 place-items-center rounded-full bg-muted text-[0.6875rem] font-semibold"
						>
							{i + 1}
						</span>
						{step}
					</li>
				{/each}
			</ol>
			<div>
				<Button disabled={enabling} onclick={onenable}>
					{#if enabling}<Spinner data-icon="inline-start" />{/if}
					Enable
				</Button>
			</div>
		</div>

		<figure class="flex flex-col gap-2 select-none">
			<div
				class="flex flex-col gap-0.5 rounded-lg bg-background px-2 py-3 text-sm text-muted-foreground ring-1 ring-foreground/10"
				aria-hidden="true"
			>
				<div class="flex h-6 items-center gap-1 px-1 text-[0.6875rem] font-semibold tracking-wide">
					<IconChevronDown class="size-3" />
					TEMP VOICE
				</div>
				<div class="flex h-6.5 items-center gap-1.5 px-2">
					<IconVolume class="size-4" />
					[+] Create channel
				</div>
				<div class="flex h-6.5 items-center gap-1.5 px-2">
					<IconVolume class="size-4" />
					Alex’s channel
				</div>
				{#each preview as member (member.name)}
					<div class="flex h-6 items-center gap-2 pl-8 text-foreground">
						<span
							class="grid size-5 place-items-center rounded-full text-[0.625rem] font-semibold text-black/70"
							style:background-color={member.color}
						>
							{member.name[0]}
						</span>
						{member.name}
						{#if member.owner}
							<IconCrown class="size-3.5 text-amber-500" />
						{/if}
					</div>
				{/each}
			</div>
			<figcaption class="text-center text-muted-foreground">What users see in Discord</figcaption>
		</figure>
	</Card.Content>
</Card.Root>
