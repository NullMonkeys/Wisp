<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import * as Empty from '#lib/components/ui/empty/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import ApiKeysTable from './api-keys-table.svelte';
	import CreateKeyDialog from './create-key-dialog.svelte';
	import DeleteKeyDialog from './delete-key-dialog.svelte';

	import type { ApiKeyDto, ApiKeyListResponse } from '#lib/api/v1/types.gen.ts';

	import { API_REFERENCE_URL, activeCount } from '#lib/api-keys.ts';
	import { IconAlertTriangle, IconKey, IconPlus } from '@tabler/icons-svelte';
	import { invalidate } from '$app/navigation';

	let { apiKeys }: { apiKeys: ApiKeyListResponse | null } = $props();

	let creating = $state(false);
	let deleting = $state(false);
	let toDelete = $state<ApiKeyDto | null>(null);
	let retrying = $state(false);

	let active = $derived(apiKeys ? activeCount(apiKeys.keys) : 0);
	let atLimit = $derived(apiKeys !== null && active >= apiKeys.limit);

	function askToDelete(key: ApiKeyDto) {
		toDelete = key;
		deleting = true;
	}

	async function retry() {
		retrying = true;
		try {
			await invalidate('app:api-keys');
		} finally {
			retrying = false;
		}
	}
</script>

<Card.Root>
	<Card.Header>
		<Card.Title id="api-keys">API keys</Card.Title>
		<Card.Description>
			Use Wisp’s API from your own scripts and tools.
			<!-- eslint-disable-next-line svelte/no-navigation-without-resolve -->
			<a class="underline underline-offset-2" href={API_REFERENCE_URL} data-sveltekit-reload>
				Read the API reference
			</a>
		</Card.Description>
		{#if apiKeys?.keys.length}
			<Card.Action>
				<Button disabled={atLimit} onclick={() => (creating = true)}>
					<IconPlus data-icon="inline-start" />
					Create key
				</Button>
			</Card.Action>
		{/if}
	</Card.Header>
	<Card.Content class="flex flex-col gap-3">
		{#if !apiKeys}
			<Empty.Root class="border border-dashed py-10">
				<Empty.Header>
					<Empty.Media variant="icon" class="rounded-full">
						<IconAlertTriangle class="text-muted-foreground" />
					</Empty.Media>
					<Empty.Title>Couldn’t load your API keys</Empty.Title>
					<Empty.Description>
						Something went wrong on our side. Try again in a moment.
					</Empty.Description>
				</Empty.Header>
				<Empty.Content>
					<Button variant="outline" disabled={retrying} onclick={retry}>Try again</Button>
				</Empty.Content>
			</Empty.Root>
		{:else if apiKeys.keys.length === 0}
			<Empty.Root class="border border-dashed py-10">
				<Empty.Header>
					<Empty.Media variant="icon" class="rounded-full">
						<IconKey class="text-muted-foreground" />
					</Empty.Media>
					<Empty.Title>No API keys yet</Empty.Title>
					<Empty.Description>
						Create a key to read your servers or change their settings from your own code.
					</Empty.Description>
				</Empty.Header>
				<Empty.Content>
					<Button onclick={() => (creating = true)}>
						<IconPlus data-icon="inline-start" />
						Create key
					</Button>
				</Empty.Content>
			</Empty.Root>
		{:else}
			<ApiKeysTable keys={apiKeys.keys} ondelete={askToDelete} />
			<p class="text-xs text-muted-foreground">
				{#if atLimit}
					You’ve reached the limit of {apiKeys.limit} keys. Delete one to create another.
				{:else}
					{active} of {apiKeys.limit} keys in use{active < apiKeys.keys.length
						? '. Expired keys don’t count'
						: ''}.
				{/if}
			</p>
		{/if}
	</Card.Content>
</Card.Root>

<CreateKeyDialog bind:open={creating} />
<DeleteKeyDialog bind:open={deleting} apiKey={toDelete} />
