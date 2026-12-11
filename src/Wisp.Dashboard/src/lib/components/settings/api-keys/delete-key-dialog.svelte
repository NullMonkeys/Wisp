<script lang="ts">
	import * as Dialog from '#lib/components/ui/dialog/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	import type { ApiKeyDto } from '#lib/api/v1/types.gen.ts';

	import { deleteApiKey } from '#lib/api/v1/sdk.gen.ts';
	import { invalidate } from '$app/navigation';
	import { toast } from 'svelte-sonner';

	let {
		open = $bindable(false),
		apiKey
	}: {
		open?: boolean;
		apiKey: ApiKeyDto | null;
	} = $props();

	let deleting = $state(false);

	async function confirm() {
		if (!apiKey) return;
		deleting = true;
		try {
			const { response, error } = await deleteApiKey({ path: { keyId: apiKey.id } });
			if (!response?.ok && response?.status !== 404) {
				toast.error("Couldn't delete the key", {
					description: error?.detail ?? 'Try again in a moment.'
				});
				return;
			}

			await invalidate('app:api-keys');
			toast.success('Key deleted');
			open = false;
		} finally {
			deleting = false;
		}
	}
</script>

<Dialog.Root bind:open={() => open, (value) => !deleting && (open = value)}>
	<Dialog.Content showCloseButton={false}>
		<Dialog.Header>
			<Dialog.Title>Delete “{apiKey?.name}”?</Dialog.Title>
			<Dialog.Description>
				Anything using this key will stop working right away. This can’t be undone.
			</Dialog.Description>
		</Dialog.Header>
		<Dialog.Footer>
			<Dialog.Close disabled={deleting}>
				{#snippet child({ props })}
					<Button variant="outline" {...props}>Cancel</Button>
				{/snippet}
			</Dialog.Close>
			<Button variant="destructive" disabled={deleting} onclick={confirm}>
				{#if deleting}<Spinner data-icon="inline-start" />{/if}
				Delete key
			</Button>
		</Dialog.Footer>
	</Dialog.Content>
</Dialog.Root>
