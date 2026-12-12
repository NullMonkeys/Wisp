<script lang="ts">
	import * as Dialog from '#lib/components/ui/dialog/index.ts';
	import * as Field from '#lib/components/ui/field/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Input } from '#lib/components/ui/input/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	let {
		open = $bindable(false),
		creating,
		oncreate
	}: {
		open: boolean;
		creating: boolean;
		oncreate: (name: string) => void;
	} = $props();

	let name = $state('');

	let ready = $derived(name.trim().length > 0);

	function submit(event: SubmitEvent) {
		event.preventDefault();
		if (ready) oncreate(name.trim());
	}
</script>

<Dialog.Root bind:open>
	<Dialog.Content>
		<form class="contents" onsubmit={submit}>
			<Dialog.Header>
				<Dialog.Title>New workflow</Dialog.Title>
				<Dialog.Description>
					It opens as an empty draft. Start by adding a trigger, the thing that makes it run.
				</Dialog.Description>
			</Dialog.Header>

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

			<Dialog.Footer>
				<Button type="submit" disabled={!ready || creating}>
					{#if creating}<Spinner data-icon="inline-start" />{/if}
					Create draft
				</Button>
			</Dialog.Footer>
		</form>
	</Dialog.Content>
</Dialog.Root>
