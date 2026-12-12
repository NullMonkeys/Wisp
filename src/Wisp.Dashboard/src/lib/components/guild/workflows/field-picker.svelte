<script lang="ts">
	import * as Select from '#lib/components/ui/select/index.ts';

	let {
		id,
		value,
		options,
		placeholder,
		optional = false,
		onchange
	}: {
		id: string;
		value: string;
		options: { value: string; label: string }[];
		placeholder: string;
		optional?: boolean;
		onchange: (value: string) => void;
	} = $props();

	const NONE = '__none';

	let label = $derived(
		options.find((o) => o.value === value)?.label ?? (value ? 'Unknown' : placeholder)
	);
</script>

<Select.Root
	type="single"
	value={value || NONE}
	onValueChange={(v: string) => onchange(v === NONE ? '' : v)}
>
	<Select.Trigger {id} class="w-full">
		<span class={['truncate', !value && 'text-muted-foreground']}>{label}</span>
	</Select.Trigger>
	<Select.Content>
		{#if optional}
			<Select.Item value={NONE} label={placeholder} />
		{/if}
		{#each options as option (option.value)}
			<Select.Item value={option.value} label={option.label} />
		{/each}
	</Select.Content>
</Select.Root>
