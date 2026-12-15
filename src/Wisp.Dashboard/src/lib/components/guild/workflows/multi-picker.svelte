<script lang="ts">
	import * as Select from '#lib/components/ui/select/index.ts';

	let {
		id,
		value,
		options,
		placeholder,
		onchange
	}: {
		id: string;
		value: string[];
		options: { value: string; label: string }[];
		placeholder: string;
		onchange: (value: string[]) => void;
	} = $props();

	let label = $derived(
		value.length
			? value.map((v) => options.find((o) => o.value === v)?.label ?? 'Unknown').join(', ')
			: placeholder
	);
</script>

<Select.Root type="multiple" {value} onValueChange={(v: string[]) => onchange(v)}>
	<Select.Trigger {id} class="w-full">
		<span class={['truncate', !value.length && 'text-muted-foreground']}>{label}</span>
	</Select.Trigger>
	<Select.Content>
		{#each options as option (option.value)}
			<Select.Item value={option.value} label={option.label} />
		{/each}
	</Select.Content>
</Select.Root>
