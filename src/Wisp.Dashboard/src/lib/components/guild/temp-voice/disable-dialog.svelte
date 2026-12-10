<script lang="ts">
	import * as Dialog from '#lib/components/ui/dialog/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	import type { TempChannelInfo } from '#lib/api/v1/types.gen.ts';

	let {
		open = $bindable(false),
		channels,
		disabling,
		onconfirm
	}: {
		open?: boolean;
		// `null` when we don't know which channels are open yet
		channels: TempChannelInfo[] | null;
		disabling: boolean;
		onconfirm: () => void;
	} = $props();

	let memberCount = $derived(channels?.reduce((n, c) => n + c.members.length, 0) ?? 0);

	const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`;

	let deleted = $derived(
		channels
			? `all ${plural(channels.length, 'temp channel', 'temp channels')}`
			: 'every temp channel'
	);
</script>

<Dialog.Root bind:open={() => open, (value) => !disabling && (open = value)}>
	<Dialog.Content showCloseButton={false}>
		<Dialog.Header>
			<Dialog.Title>Turn off Temp Voice?</Dialog.Title>
			<Dialog.Description class="flex flex-col gap-1.5">
				<span>
					Wisp will delete the hub, its category and
					<strong class="font-medium text-foreground">{deleted}</strong>.
				</span>
				{#if !channels}
					<span>Anyone in those channels will be disconnected.</span>
				{:else if memberCount}
					<span>
						{plural(memberCount, 'member', 'members')} in them will be disconnected.
					</span>
				{/if}
			</Dialog.Description>
		</Dialog.Header>
		<Dialog.Footer>
			<Dialog.Close disabled={disabling}>
				{#snippet child({ props })}
					<Button variant="outline" {...props}>Cancel</Button>
				{/snippet}
			</Dialog.Close>
			<Button variant="destructive" disabled={disabling} onclick={onconfirm}>
				{#if disabling}<Spinner data-icon="inline-start" />{/if}
				Turn off
			</Button>
		</Dialog.Footer>
	</Dialog.Content>
</Dialog.Root>
