<script lang="ts">
	import * as Dialog from '#lib/components/ui/dialog/index.ts';
	import * as Field from '#lib/components/ui/field/index.ts';
	import * as InputGroup from '#lib/components/ui/input-group/index.ts';
	import * as Select from '#lib/components/ui/select/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Input } from '#lib/components/ui/input/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	import { createApiKey } from '#lib/api/v1/sdk.gen.ts';
	import {
		DEFAULT_EXPIRY,
		NAME_MAX_LENGTH,
		expiresInDays,
		expiryOptions,
		nameError,
		type Expiry
	} from '#lib/api-keys.ts';
	import { IconCheck, IconCopy } from '@tabler/icons-svelte';
	import { invalidate } from '$app/navigation';
	import { toast } from 'svelte-sonner';

	let { open = $bindable(false) }: { open?: boolean } = $props();

	let name = $state('');
	let expiry = $state<Expiry>(DEFAULT_EXPIRY);
	let creating = $state(false);
	let error = $state<string>();
	let key = $state<string | null>(null);
	let copied = $state(false);
	let keyInput = $state<HTMLInputElement | null>(null);

	let expiryLabel = $derived(expiryOptions.find((o) => o.value === expiry)?.label);

	function reset() {
		name = '';
		expiry = DEFAULT_EXPIRY;
		error = undefined;
		key = null;
		copied = false;
	}

	function setOpen(value: boolean) {
		if (creating) return;
		open = value;
		if (!value) setTimeout(reset, 200);
	}

	async function create(event: SubmitEvent) {
		event.preventDefault();
		if (!name.trim()) {
			error = 'Give the key a name.';
			return;
		}

		creating = true;
		error = undefined;
		try {
			const { data, error: problem } = await createApiKey({
				body: { name, expiresInDays: expiresInDays(expiry) }
			});

			if (!data) {
				error = nameError(problem);
				if (!error) {
					toast.error("Couldn't create the key", {
						description: problem?.detail ?? 'Try again in a moment.'
					});
				}
				return;
			}

			key = data.key;
			await invalidate('app:api-keys');
		} finally {
			creating = false;
		}
	}

	async function copy() {
		if (!key) return;
		try {
			await navigator.clipboard.writeText(key);
			copied = true;
			setTimeout(() => (copied = false), 2000);
		} catch {
			toast.error("Couldn't copy the key", { description: 'Select it and copy it yourself.' });
		}
	}
</script>

<Dialog.Root bind:open={() => open, setOpen}>
	<Dialog.Content showCloseButton={!creating} interactOutsideBehavior={key ? 'ignore' : 'close'}>
		{#if key}
			<Dialog.Header>
				<Dialog.Title>Copy your new key</Dialog.Title>
				<Dialog.Description>
					You won’t be able to see it again. Keep it somewhere safe, like a password manager.
				</Dialog.Description>
			</Dialog.Header>
			<InputGroup.Root>
				<InputGroup.Input
					bind:ref={keyInput}
					readonly
					value={key}
					aria-label="API key"
					class="font-mono"
					onfocus={() => keyInput?.select()}
				/>
				<InputGroup.Addon align="inline-end">
					<InputGroup.Button
						size="icon-xs"
						aria-label={copied ? 'Copied' : 'Copy key'}
						onclick={copy}
					>
						{#if copied}<IconCheck />{:else}<IconCopy />{/if}
					</InputGroup.Button>
				</InputGroup.Addon>
			</InputGroup.Root>
			<Dialog.Footer>
				<Button onclick={() => setOpen(false)}>Done</Button>
			</Dialog.Footer>
		{:else}
			<form class="contents" onsubmit={create}>
				<Dialog.Header>
					<Dialog.Title>Create API key</Dialog.Title>
					<Dialog.Description>
						A key can do what you can in Wisp, in the servers you manage.
					</Dialog.Description>
				</Dialog.Header>

				<Field.Group>
					<Field.Field data-invalid={error ? true : undefined}>
						<Field.Label for="api-key-name">Name</Field.Label>
						<Input
							id="api-key-name"
							bind:value={name}
							maxlength={NAME_MAX_LENGTH}
							placeholder="Home Assistant"
							autocomplete="off"
							aria-invalid={error ? true : undefined}
							disabled={creating}
						/>
						<Field.Description>So you can tell your keys apart.</Field.Description>
						{#if error}<Field.Error>{error}</Field.Error>{/if}
					</Field.Field>

					<Field.Field>
						<Field.Label for="api-key-expiry">Expires</Field.Label>
						<Select.Root type="single" bind:value={expiry} disabled={creating}>
							<Select.Trigger id="api-key-expiry" class="w-full">{expiryLabel}</Select.Trigger>
							<Select.Content>
								{#each expiryOptions as option (option.value)}
									<Select.Item value={option.value} label={option.label} />
								{/each}
							</Select.Content>
						</Select.Root>
					</Field.Field>
				</Field.Group>

				<Dialog.Footer>
					<Dialog.Close disabled={creating}>
						{#snippet child({ props })}
							<Button variant="outline" {...props}>Cancel</Button>
						{/snippet}
					</Dialog.Close>
					<Button type="submit" disabled={creating}>
						{#if creating}<Spinner data-icon="inline-start" />{/if}
						Create key
					</Button>
				</Dialog.Footer>
			</form>
		{/if}
	</Dialog.Content>
</Dialog.Root>
