<script lang="ts">
	import { Badge } from '#lib/components/ui/badge/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';

	import type { WorkflowRunDto } from '#lib/api/v1/types.gen.ts';

	import { IconCheck, IconX } from '@tabler/icons-svelte';

	let {
		runs,
		active,
		onpick,
		onclose
	}: {
		runs: WorkflowRunDto[];
		active: string | null;
		onpick: (id: string | null) => void;
		onclose: () => void;
	} = $props();

	const when = new Intl.RelativeTimeFormat(undefined, { numeric: 'auto' });

	function ago(iso: string | undefined) {
		if (!iso) return '';
		const seconds = Math.round((Date.parse(iso) - Date.now()) / 1000);
		const abs = Math.abs(seconds);
		if (abs < 60) return when.format(seconds, 'second');
		if (abs < 3600) return when.format(Math.round(seconds / 60), 'minute');
		if (abs < 86400) return when.format(Math.round(seconds / 3600), 'hour');
		return when.format(Math.round(seconds / 86400), 'day');
	}

	function path(run: WorkflowRunDto) {
		const failed = run.steps.find((s) => s.failed);
		if (failed) return `Stopped after ${run.steps.length} steps`;
		const branch = run.steps.find((s) => s.output === 'yes' || s.output === 'no');
		return `${branch ? (branch.output === 'yes' ? 'Yes · ' : 'No · ') : ''}${run.steps.length} steps`;
	}
</script>

<section class="flex h-56 flex-col border-t bg-background" aria-label="Runs">
	<div class="flex h-10 shrink-0 items-center gap-2 pr-2 pl-3.5">
		<h2 class="text-sm font-semibold">Runs</h2>
		<span class="text-[0.6875rem] text-muted-foreground">
			Pick a run to see its path on the canvas.
		</span>
		<Button variant="ghost" size="icon" class="ml-auto" aria-label="Close runs" onclick={onclose}>
			<IconX />
		</Button>
	</div>
	<div class="min-h-0 flex-1 overflow-auto px-2 pb-2">
		{#if runs.length}
			<table class="w-full border-separate border-spacing-0 text-xs">
				<thead>
					<tr class="text-left text-[0.6875rem] text-muted-foreground">
						<th scope="col" class="sticky top-0 border-b bg-background px-2 py-1.5 font-medium">
							Result
						</th>
						<th scope="col" class="sticky top-0 border-b bg-background px-2 py-1.5 font-medium">
							Event
						</th>
						<th scope="col" class="sticky top-0 border-b bg-background px-2 py-1.5 font-medium">
							Path
						</th>
						<th scope="col" class="sticky top-0 border-b bg-background px-2 py-1.5 font-medium">
							Took
						</th>
						<th scope="col" class="sticky top-0 border-b bg-background px-2 py-1.5 font-medium">
							When
						</th>
					</tr>
				</thead>
				<tbody>
					{#each runs as run (run.id)}
						<tr class={['hover:bg-muted/50', active === run.id && 'bg-muted']}>
							<td class="border-b px-2 py-1">
								<button
									type="button"
									class={[
										'inline-flex h-6 items-center gap-1.5 font-medium',
										run.status === 'Failed' && 'text-destructive'
									]}
									aria-pressed={active === run.id}
									onclick={() => onpick(active === run.id ? null : run.id)}
								>
									{#if run.status === 'Failed'}<IconX class="size-3.5" />{:else}<IconCheck
											class="size-3.5"
										/>{/if}
									{run.status}
								</button>
							</td>
							<td class="border-b px-2 py-1">
								<span class="inline-flex items-center gap-1.5">
									{run.summary}
									{#if run.test}<Badge variant="outline">Test</Badge>{/if}
								</span>
							</td>
							<td class="border-b px-2 py-1 whitespace-nowrap">{path(run)}</td>
							<td class="border-b px-2 py-1 tabular-nums">{run.durationMs ?? 0} ms</td>
							<td class="border-b px-2 py-1 whitespace-nowrap">{ago(run.createdAt)}</td>
						</tr>
					{/each}
				</tbody>
			</table>
		{:else}
			<p class="px-1.5 py-1 text-xs text-muted-foreground">
				No runs yet. Test run tries the draft with you as the example member.
			</p>
		{/if}
	</div>
</section>
