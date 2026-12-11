<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import * as Empty from '#lib/components/ui/empty/index.ts';
	import * as Field from '#lib/components/ui/field/index.ts';
	import * as Kbd from '#lib/components/ui/kbd/index.ts';
	import { Badge } from '#lib/components/ui/badge/index.ts';
	import { Switch } from '#lib/components/ui/switch/index.ts';

	import { IconKey } from '@tabler/icons-svelte';
	import { preferences } from '#lib/preferences.svelte.ts';
	import { shortcuts } from '#lib/shortcuts.ts';
</script>

<svelte:head>
	<title>Settings | Wisp</title>
</svelte:head>

<main class="mx-auto flex w-full max-w-250 flex-col gap-6 px-4 py-10">
	<div class="flex flex-col gap-0.5">
		<h1 class="text-base font-semibold">Settings</h1>
		<p class="text-xs text-muted-foreground">Choose how the dashboard works for you.</p>
	</div>

	<section aria-labelledby="keyboard-shortcuts">
		<Card.Root>
			<Card.Header>
				<Card.Title id="keyboard-shortcuts">Keyboard shortcuts</Card.Title>
				<Card.Description>Saved in this browser.</Card.Description>
			</Card.Header>
			<Card.Content class="flex flex-col gap-4">
				<Field.Field orientation="horizontal">
					<Field.Content>
						<Field.Label for="shortcuts">Use keyboard shortcuts</Field.Label>
						<Field.Description>
							Turn these off if you use voice control or another tool that types letters, so they
							don’t go off by accident.
						</Field.Description>
					</Field.Content>
					<Switch id="shortcuts" bind:checked={preferences.shortcuts} />
				</Field.Field>

				<dl
					class={['flex flex-col gap-2 transition-opacity', !preferences.shortcuts && 'opacity-50']}
				>
					{#each Object.values(shortcuts) as shortcut (shortcut.label)}
						<div class="flex items-center justify-between gap-2">
							<dt class="text-muted-foreground">{shortcut.label}</dt>
							<dd>
								<Kbd.Group>
									{#each shortcut.keys as key, i (i)}
										<Kbd.Root>{key}</Kbd.Root>
									{/each}
								</Kbd.Group>
							</dd>
						</div>
					{/each}
				</dl>
			</Card.Content>
		</Card.Root>
	</section>

	<section aria-labelledby="api-keys">
		<Card.Root>
			<Card.Header>
				<Card.Title id="api-keys" class="flex items-center gap-2">
					API keys
					<Badge variant="secondary">Coming soon</Badge>
				</Card.Title>
				<Card.Description>Use Wisp’s API from your own scripts and tools.</Card.Description>
			</Card.Header>
			<Card.Content>
				<Empty.Root class="border border-dashed py-10">
					<Empty.Header>
						<Empty.Media variant="icon" class="rounded-full">
							<IconKey class="text-muted-foreground" />
						</Empty.Media>
						<Empty.Title>API keys are on their way</Empty.Title>
						<Empty.Description>
							You’ll be able to create and revoke your own keys here.
						</Empty.Description>
					</Empty.Header>
				</Empty.Root>
			</Card.Content>
		</Card.Root>
	</section>
</main>
