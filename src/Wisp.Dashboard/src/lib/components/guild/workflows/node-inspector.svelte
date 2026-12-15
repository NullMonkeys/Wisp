<script lang="ts">
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Input } from '#lib/components/ui/input/index.ts';
	import { Switch } from '#lib/components/ui/switch/index.ts';
	import { Textarea } from '#lib/components/ui/textarea/index.ts';

	import FieldPicker from './field-picker.svelte';
	import MultiPicker from './multi-picker.svelte';
	import PinGlyph from './pin-glyph.svelte';

	import type {
		WorkflowField,
		WorkflowNodeDefinition,
		WorkflowPin,
		WorkflowRunStepDto
	} from '#lib/api/v1/types.gen.ts';
	import { nodeIcon, TRIGGER_TILE } from './icons.ts';
	import {
		ids,
		inputsOf,
		templateRoots,
		TEMPLATE_PREFIX,
		type Catalog,
		type FlowEdge,
		type FlowNode,
		type Values
	} from '#lib/workflows.ts';
	import { IconAlertTriangle, IconCopy, IconTrash, IconX } from '@tabler/icons-svelte';

	type Option = { value: string; label: string };

	let {
		node,
		def,
		nodes,
		edges,
		catalog,
		options,
		problems,
		step,
		skipped,
		onvalues,
		ondisconnect,
		onduplicate,
		ondelete
	}: {
		node: FlowNode;
		def: WorkflowNodeDefinition;
		nodes: FlowNode[];
		edges: FlowEdge[];
		catalog: Catalog;
		options: { text: Option[]; voice: Option[]; categories: Option[]; roles: Option[] };
		problems: string[];
		step: WorkflowRunStepDto | undefined;
		skipped: boolean;
		onvalues: (values: Values) => void;
		ondisconnect: (edgeId: string) => void;
		onduplicate: () => void;
		ondelete: () => void;
	} = $props();

	let Icon = $derived(nodeIcon(def.type));
	let values = $derived(node.data.values);
	let pins = $derived(
		inputsOf(def, values).filter((p) => p.type !== 'Exec' && !p.id.startsWith(TEMPLATE_PREFIX))
	);
	let outs = $derived((def.outputs ?? []).filter((p) => p.type !== 'Exec'));

	const text = (key: string) => {
		const value = values[key];
		return typeof value === 'string' ? value : '';
	};
	const set = (key: string, value: unknown) => onvalues({ ...values, [key]: value });
	const dom = (key: string) => `wf-${node.id}-${key}`;

	function wireInto(pin: string) {
		const edge = edges.find((e) => e.target === node.id && e.targetHandle === pin);
		if (!edge) return null;
		const source = nodes.find((n) => n.id === edge.source);
		const title = source ? (catalog.get(source.data.type)?.title ?? source.data.type) : 'Unknown';
		return { id: edge.id, label: `${title} › ${edge.sourceHandle}` };
	}

	function pickerFor(kind: string, required = false) {
		switch (kind) {
			case 'Channel':
			case 'TextChannel':
				return { options: options.text, placeholder: 'Pick a channel' };
			case 'VoiceChannel':
				return {
					options: options.voice,
					placeholder: required ? 'Pick a voice channel' : 'Any voice channel'
				};
			case 'Category':
				return { options: options.categories, placeholder: 'No category' };
			default:
				return { options: options.roles, placeholder: 'Pick a role' };
		}
	}

	function chips(field: WorkflowField) {
		return templateRoots(values[field.id]).map((r) => ({
			label: `{${r}}`,
			wire: wireInto(TEMPLATE_PREFIX + r)
		}));
	}

	let runNote = $derived(
		step
			? {
					title: step.failed ? 'Failed in this run' : 'In this run',
					text: step.note ?? 'Done.',
					failed: !!step.failed
				}
			: skipped
				? { title: 'Skipped in this run', text: 'The run didn’t get to this step.', failed: false }
				: null
	);
</script>

{#snippet pinRow(pin: WorkflowPin)}
	{@const wire = wireInto(pin.id)}
	<div class="flex flex-col gap-1.5">
		<span class="text-xs font-medium">
			{pin.label.charAt(0).toUpperCase() + pin.label.slice(1)}
		</span>
		{#if wire}
			<div class="flex min-h-7.5 items-center gap-2 rounded-md bg-muted py-0.5 pr-0.5 pl-2.5">
				<PinGlyph type={pin.type} on />
				<span class="min-w-0 flex-1 truncate text-xs font-medium">{wire.label}</span>
				<Button
					variant="ghost"
					size="icon-xs"
					aria-label="Disconnect {pin.label}"
					onclick={() => ondisconnect(wire.id)}
				>
					<IconX />
				</Button>
			</div>
		{:else if pin.literal && pin.type === 'Number'}
			<Input
				id={dom(pin.id)}
				type="number"
				class="w-28 tabular-nums"
				value={typeof values[pin.id] === 'number' ? String(values[pin.id]) : ''}
				oninput={(e: Event) => {
					const raw = (e.currentTarget as HTMLInputElement).value;
					set(pin.id, raw === '' ? null : Number(raw));
				}}
			/>
			<p class="text-[0.6875rem] text-muted-foreground">Or connect a number pin.</p>
		{:else if pin.literal && pin.type === 'Emoji'}
			<Input
				id={dom(pin.id)}
				class="w-28"
				placeholder="👍"
				value={text(pin.id)}
				oninput={(e: Event) => set(pin.id, (e.currentTarget as HTMLInputElement).value)}
			/>
			<p class="text-[0.6875rem] text-muted-foreground">
				Paste an emoji, or type a custom emoji’s name. Or connect an emoji pin.
			</p>
		{:else if pin.literal && pin.multiple}
			<MultiPicker
				id={dom(pin.id)}
				value={ids(values[pin.id])}
				options={pickerFor(pin.picker ?? pin.type).options}
				placeholder="Pick {pin.label}"
				onchange={(v) => set(pin.id, v)}
			/>
			<p class="text-[0.6875rem] text-muted-foreground">
				Or connect a {pin.type.toLowerCase()} pin.
			</p>
		{:else if pin.literal}
			{@const picker = pickerFor(pin.picker ?? pin.type, true)}
			<FieldPicker
				id={dom(pin.id)}
				value={text(pin.id)}
				options={picker.options}
				placeholder={picker.placeholder}
				onchange={(v) => set(pin.id, v)}
			/>
			<p class="text-[0.6875rem] text-muted-foreground">
				Or connect a {pin.type.toLowerCase()} pin.
			</p>
		{:else}
			<div
				class="flex items-center gap-2 rounded-md border border-dashed border-foreground/25 px-2.5 py-1.5 text-xs text-muted-foreground"
			>
				<PinGlyph type={pin.type} />
				Not connected. Drag a wire into the {pin.label} pin.
			</div>
		{/if}
	</div>
{/snippet}

<div class="flex flex-col gap-4 p-4">
	<div class="flex items-center gap-2.5">
		<span
			class={[
				'grid size-8 shrink-0 place-items-center rounded-lg',
				def.kind === 'Trigger' ? TRIGGER_TILE : 'bg-muted'
			]}
		>
			<Icon class="size-4" />
		</span>
		<div class="flex min-w-0 flex-1 flex-col leading-tight">
			<span class="text-[0.625rem] font-semibold tracking-wide text-muted-foreground uppercase">
				{def.kind}
			</span>
			<h2 class="truncate text-sm font-semibold">{def.title}</h2>
		</div>
		{#if def.kind !== 'Trigger'}
			<Button
				variant="ghost"
				size="icon"
				aria-label="Duplicate node"
				title="Duplicate"
				onclick={onduplicate}
			>
				<IconCopy />
			</Button>
		{/if}
		<Button variant="ghost" size="icon" aria-label="Delete node" title="Delete" onclick={ondelete}>
			<IconTrash />
		</Button>
	</div>
	<p class="-mt-1.5 text-xs/relaxed text-muted-foreground">{def.description}</p>

	{#if runNote}
		<div
			class={[
				'flex flex-col gap-0.5 rounded-lg px-3 py-2.5 text-xs/relaxed',
				runNote.failed ? 'bg-destructive/10' : 'bg-muted'
			]}
		>
			<span
				class={[
					'text-[0.625rem] font-semibold tracking-wide uppercase',
					runNote.failed ? 'text-destructive' : 'text-muted-foreground'
				]}
			>
				{runNote.title}
			</span>
			<p>{runNote.text}</p>
		</div>
	{/if}

	{#if problems.length}
		<ul class="flex flex-col gap-1.5">
			{#each problems as problem (problem)}
				<li class="flex items-start gap-2 text-xs/relaxed text-destructive">
					<IconAlertTriangle class="mt-0.5 size-3.5 shrink-0" />
					{problem}
				</li>
			{/each}
		</ul>
	{/if}

	{#each pins as pin (pin.id)}
		{@render pinRow(pin)}
	{/each}

	{#each def.fields ?? [] as field (field.id)}
		{#if field.kind === 'Toggle'}
			<div class="flex items-start justify-between gap-3">
				<label for={dom(field.id)} class="flex flex-col gap-0.5">
					<span class="text-xs font-medium">{field.label}</span>
					{#if field.help}<span class="text-[0.6875rem] text-muted-foreground">
							{field.help}
						</span>{/if}
				</label>
				<Switch
					id={dom(field.id)}
					checked={values[field.id] === true}
					onCheckedChange={(v) => set(field.id, v)}
				/>
			</div>
		{:else}
			<div class="flex flex-col gap-1.5">
				<div class="flex items-baseline justify-between gap-2">
					<label for={dom(field.id)} class="text-xs font-medium">{field.label}</label>
					{#if field.maxLength && field.kind === 'Template'}
						<span class="text-[0.6875rem] text-muted-foreground tabular-nums">
							{text(field.id).length} / {field.maxLength}
						</span>
					{/if}
				</div>
				{#if field.kind === 'Template' && (field.maxLength ?? 0) > 100}
					<Textarea
						id={dom(field.id)}
						rows={4}
						value={text(field.id)}
						maxlength={field.maxLength ?? undefined}
						oninput={(e: Event) => set(field.id, (e.currentTarget as HTMLTextAreaElement).value)}
					/>
				{:else if field.kind === 'Text' || field.kind === 'Template' || field.kind === 'Cron' || field.kind === 'TimeZone'}
					<Input
						id={dom(field.id)}
						class={field.kind === 'Cron' ? 'font-mono' : ''}
						value={text(field.id)}
						maxlength={field.maxLength ?? undefined}
						spellcheck={false}
						oninput={(e: Event) => set(field.id, (e.currentTarget as HTMLInputElement).value)}
					/>
				{:else if field.kind === 'Number'}
					<Input
						id={dom(field.id)}
						type="number"
						class="w-24 tabular-nums"
						min={field.min ?? undefined}
						max={field.max ?? undefined}
						value={typeof values[field.id] === 'number' ? String(values[field.id]) : ''}
						oninput={(e: Event) => {
							const raw = (e.currentTarget as HTMLInputElement).value;
							set(field.id, raw === '' ? null : Number(raw));
						}}
					/>
				{:else if field.kind === 'Choice'}
					<div class="flex gap-0.5 rounded-lg bg-muted p-0.5" role="group" aria-label={field.label}>
						{#each field.choices ?? [] as choice (choice.value)}
							<button
								type="button"
								aria-pressed={values[field.id] === choice.value}
								class="h-6 flex-1 rounded-md text-[0.7rem] font-medium text-muted-foreground aria-pressed:bg-background aria-pressed:text-foreground aria-pressed:shadow-sm"
								onclick={() => set(field.id, choice.value)}
							>
								{choice.label}
							</button>
						{/each}
					</div>
				{:else}
					{@const picker = pickerFor(field.kind)}
					<FieldPicker
						id={dom(field.id)}
						value={text(field.id)}
						options={picker.options}
						placeholder={picker.placeholder}
						optional={!field.required}
						onchange={(v) => set(field.id, v)}
					/>
				{/if}
				{#if field.kind === 'Template'}
					{@const placeholders = chips(field)}
					{#if placeholders.length}
						<div class="flex flex-wrap gap-1.5">
							{#each placeholders as chip (chip.label)}
								<span
									class={[
										'inline-flex h-6 items-center gap-1.5 rounded-full px-2 text-[0.6875rem]',
										chip.wire ? 'bg-muted' : 'border border-dashed border-foreground/30'
									]}
								>
									<span class="font-mono font-medium">{chip.label}</span>
									<span class="text-muted-foreground">
										{chip.wire ? `from ${chip.wire.label}` : 'not connected'}
									</span>
								</span>
							{/each}
						</div>
					{/if}
					<p class="text-[0.6875rem]/relaxed text-muted-foreground">
						Type {'{name}'} to add an input pin. {'{member}'} mentions someone, {'{member.name}'} writes
						their name.
					</p>
				{:else if field.help}
					<p class="text-[0.6875rem]/relaxed text-muted-foreground">{field.help}</p>
				{/if}
			</div>
		{/if}
	{/each}

	{#if outs.length}
		<div class="flex flex-col gap-2 border-t border-dashed pt-3">
			<span class="text-[0.625rem] font-semibold tracking-wide text-muted-foreground uppercase">
				Outputs
			</span>
			{#each outs as out (out.id)}
				<div class="flex items-center gap-2 text-xs">
					<PinGlyph type={out.type} />
					<span class="font-medium">{out.label}</span>
					<span class="truncate text-muted-foreground">{out.description}</span>
				</div>
			{/each}
		</div>
	{/if}
</div>
