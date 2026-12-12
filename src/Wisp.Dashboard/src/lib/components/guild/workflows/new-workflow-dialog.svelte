<script lang="ts">
	import * as Dialog from '#lib/components/ui/dialog/index.ts';
	import * as Field from '#lib/components/ui/field/index.ts';
	import { Badge } from '#lib/components/ui/badge/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Input } from '#lib/components/ui/input/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	import type { WorkflowNodeDefinition } from '#lib/api/v1/types.gen.ts';

	import { nodeIcon } from './icons.ts';

	let {
		open = $bindable(false),
		triggers,
		creating,
		oncreate
	}: {
		open: boolean;
		triggers: WorkflowNodeDefinition[];
		creating: boolean;
		oncreate: (name: string, triggerType: string) => void;
	} = $props();

	let name = $state('');
	let trigger = $state<string | null>(null);

	let ready = $derived(name.trim().length > 0 && trigger !== null);

	function submit(event: SubmitEvent) {
		event.preventDefault();
		if (ready && trigger) oncreate(name.trim(), trigger);
	}
</script>

<Dialog.Root bind:open>
	<Dialog.Content class="sm:max-w-xl">
		<form class="contents" onsubmit={submit}>
			<Dialog.Header>
				<Dialog.Title>New workflow</Dialog.Title>
				<Dialog.Description>
					Pick what starts it. You add conditions and actions in the editor. It stays a draft until
					you publish it.
				</Dialog.Description>
			</Dialog.Header>

			<Field.Group>
				<Field.Field>
					<Field.Label for="workflow-name">Name</Field.Label>
					<Input
						id="workflow-name"
						bind:value={name}
						maxlength={64}
						placeholder="Welcome new members"
						autocomplete="off"
					/>
				</Field.Field>
				<Field.Set>
					<Field.Legend variant="label">Trigger</Field.Legend>
					<div class="grid gap-2 sm:grid-cols-2">
						{#each triggers as t (t.type)}
							{@const Icon = nodeIcon(t.type)}
							<button
								type="button"
								class="flex items-start gap-2.5 rounded-lg p-3 text-left ring-1 ring-border transition-colors hover:bg-muted disabled:opacity-50 disabled:hover:bg-transparent aria-pressed:bg-muted aria-pressed:ring-2 aria-pressed:ring-foreground"
								aria-pressed={trigger === t.type}
								disabled={t.available === false}
								onclick={() => (trigger = t.type)}
							>
								<span
									class="grid size-7.5 shrink-0 place-items-center rounded-md bg-foreground text-background"
								>
									<Icon class="size-4" />
								</span>
								<span class="flex min-w-0 flex-col gap-0.5">
									<span class="flex items-center gap-1.5 text-xs font-medium">
										{t.title}
										{#if t.available === false}<Badge variant="secondary">Later</Badge>{/if}
									</span>
									<span class="text-[0.6875rem] leading-snug text-muted-foreground">
										{t.description}
									</span>
								</span>
							</button>
						{/each}
					</div>
				</Field.Set>
			</Field.Group>

			<Dialog.Footer>
				<Button type="submit" disabled={!ready || creating}>
					{#if creating}<Spinner data-icon="inline-start" />{/if}
					Create draft
				</Button>
			</Dialog.Footer>
		</form>
	</Dialog.Content>
</Dialog.Root>
