<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	let { enabling, onenable }: { enabling: boolean; onenable: () => void } = $props();

	const steps = [
		'Pick the roles every new member should get.',
		'A member joins and, if your server has rules screening, accepts the rules.',
		'Wisp gives them all the picked roles at once.'
	];

	const preview = [
		{ name: 'Member', color: 'oklch(0.7 0.12 250)' },
		{ name: 'Newcomer', color: 'oklch(0.75 0.13 150)' },
		{ name: 'Announcements', color: 'oklch(0.78 0.12 70)' }
	];
</script>

<Card.Root class="[--card-spacing:--spacing(4)]">
	<Card.Content class="grid items-center gap-6 md:grid-cols-2">
		<div class="flex flex-col gap-4">
			<div class="flex flex-col gap-0.5">
				<h2 class="text-sm font-medium">Join Roles is off</h2>
				<p class="text-muted-foreground">
					Give new members their starting roles without handing them out yourself.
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
				class="flex flex-col gap-3 rounded-lg bg-background p-3 text-sm ring-1 ring-foreground/10"
				aria-hidden="true"
			>
				<div class="flex items-center gap-2.5">
					<span
						class="grid size-9 place-items-center rounded-full bg-[oklch(0.7_0.09_250)] font-semibold text-black/70"
					>
						A
					</span>
					<div class="flex flex-col">
						<span class="font-medium">Alex</span>
						<span class="text-xs text-muted-foreground">Joined just now</span>
					</div>
				</div>
				<div class="flex flex-col gap-1.5">
					<span class="text-[0.6875rem] font-semibold tracking-wide text-muted-foreground">
						ROLES
					</span>
					<div class="flex flex-wrap gap-1.5">
						{#each preview as role (role.name)}
							<span
								class="inline-flex h-6 items-center gap-1.5 rounded-md bg-muted px-2 text-xs font-medium"
							>
								<span class="size-2.5 rounded-full" style:background-color={role.color}></span>
								{role.name}
							</span>
						{/each}
					</div>
				</div>
			</div>
			<figcaption class="text-center text-muted-foreground">What new members get</figcaption>
		</figure>
	</Card.Content>
</Card.Root>
