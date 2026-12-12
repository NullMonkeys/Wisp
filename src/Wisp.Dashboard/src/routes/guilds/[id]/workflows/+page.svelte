<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import * as Empty from '#lib/components/ui/empty/index.ts';
	import { Switch } from '#lib/components/ui/switch/index.ts';

	import PixelButton from '#lib/components/pixel-button.svelte';
	import NewWorkflowDialog from '#lib/components/guild/workflows/new-workflow-dialog.svelte';
	import WorkflowStatus from '#lib/components/guild/workflows/workflow-status.svelte';

	import type { PageProps } from './$types';

	import { createWorkflow, toggleWorkflow } from '#lib/api/v1/sdk.gen.ts';
	import { nodeIcon } from '#lib/components/guild/workflows/icons.ts';
	import { IconCheck, IconInfoCircle, IconPlus, IconRoute, IconX } from '@tabler/icons-svelte';
	import { goto, invalidate } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { toast } from 'svelte-sonner';

	let { data, params }: PageProps = $props();

	let workflows = $derived(data.list.workflows);
	let triggers = $derived(data.nodes.filter((n) => n.kind === 'Trigger'));
	let titles = $derived(new Map(data.nodes.map((n) => [n.type, n.title])));

	let dialogOpen = $state(false);
	let creating = $state(false);
	let toggling = $state<string | null>(null);

	const when = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' });

	async function create(name: string, triggerType: string) {
		creating = true;
		try {
			const { data: created, error } = await createWorkflow({
				path: { id: params.id },
				body: { name, triggerType }
			});
			if (!created) {
				toast.error("Couldn't create the workflow", {
					description: error?.errors?.[0]?.reason ?? error?.detail ?? 'Try again in a moment.'
				});
				return;
			}
			dialogOpen = false;
			await goto(
				resolve('/guilds/[id]/workflows/[workflowId]', { id: params.id, workflowId: created.id })
			);
		} finally {
			creating = false;
		}
	}

	async function toggle(workflowId: string, enabled: boolean) {
		toggling = workflowId;
		try {
			const { data: updated, error } = await toggleWorkflow({
				path: { id: params.id, workflowId },
				body: { enabled }
			});
			if (!updated) {
				toast.error(enabled ? "Couldn't turn it on" : "Couldn't turn it off", {
					description: error?.errors?.[0]?.reason ?? error?.detail ?? 'Try again in a moment.'
				});
				return;
			}
			await invalidate('app:workflows');
		} finally {
			toggling = null;
		}
	}
</script>

<svelte:head>
	<title>Workflows | {data.guild.name} | Wisp</title>
</svelte:head>

<div class="mx-auto flex w-full max-w-5xl flex-col gap-4 p-4">
	<header class="flex flex-wrap items-center gap-3">
		<span class="grid size-10 shrink-0 place-items-center rounded-lg bg-muted">
			<IconRoute class="size-5" />
		</span>
		<div class="flex min-w-48 flex-1 flex-col">
			<h1 class="text-base font-semibold">Workflows</h1>
			<p class="text-xs text-muted-foreground">
				Connect a trigger to conditions and actions, and Wisp runs it for you.
			</p>
		</div>
		<PixelButton disabled={workflows.length >= data.list.max} onclick={() => (dialogOpen = true)}>
			<IconPlus data-icon="inline-start" class="size-3.5" />
			New workflow
		</PixelButton>
	</header>

	<Card.Root size="sm" class="gap-0 py-0">
		{#if workflows.length}
			<div class="overflow-x-auto">
				<table class="w-full min-w-xl border-separate border-spacing-0 text-xs">
					<thead>
						<tr class="text-left text-[0.6875rem] text-muted-foreground">
							<th scope="col" class="border-b px-3 py-2 font-medium" style="width: 44%">
								Workflow
							</th>
							<th scope="col" class="border-b px-3 py-2 font-medium" style="width: 20%">Status</th>
							<th scope="col" class="border-b px-3 py-2 font-medium" style="width: 22%">
								Last run
							</th>
							<th scope="col" class="border-b px-3 py-2 font-medium" style="width: 14%">Run it</th>
						</tr>
					</thead>
					<tbody>
						{#each workflows as workflow (workflow.id)}
							{@const Icon = nodeIcon(workflow.triggerType ?? '')}
							<tr class="hover:bg-muted/50">
								<td class="border-b px-3 py-2.5">
									<div class="flex items-center gap-2.5">
										<span
											class="grid size-7 shrink-0 place-items-center rounded-md bg-foreground text-background"
										>
											<Icon class="size-3.5" />
										</span>
										<span class="flex min-w-0 flex-col">
											<a
												class="truncate font-medium underline-offset-3 hover:underline"
												href={resolve('/guilds/[id]/workflows/[workflowId]', {
													id: params.id,
													workflowId: workflow.id
												})}
											>
												{workflow.name}
											</a>
											<span class="truncate text-muted-foreground">
												{titles.get(workflow.triggerType ?? '') ?? 'No trigger'} · {workflow.nodeCount}
												nodes
											</span>
										</span>
									</div>
								</td>
								<td class="border-b px-3 py-2.5">
									<WorkflowStatus status={workflow.status} enabled={!!workflow.enabled} />
								</td>
								<td class="border-b px-3 py-2.5">
									{#if workflow.lastRun}
										<span class="flex flex-col">
											<span
												class={[
													'inline-flex items-center gap-1 font-medium',
													workflow.lastRun.status === 'Failed' && 'text-destructive'
												]}
											>
												{#if workflow.lastRun.status === 'Failed'}<IconX
														class="size-3.5"
													/>{:else}<IconCheck class="size-3.5" />{/if}
												{workflow.lastRun.test ? 'Test run' : workflow.lastRun.status}
											</span>
											<span class="text-muted-foreground">
												{workflow.lastRun.createdAt
													? when.format(new Date(workflow.lastRun.createdAt))
													: ''}
											</span>
										</span>
									{:else}
										<span class="text-muted-foreground">Never</span>
									{/if}
								</td>
								<td class="border-b px-3 py-2.5">
									<label class="inline-flex items-center gap-2 text-muted-foreground">
										<Switch
											checked={!!workflow.enabled}
											disabled={workflow.status === 'Draft' || toggling === workflow.id}
											aria-label="Run {workflow.name}"
											onCheckedChange={(v: boolean) => toggle(workflow.id, v)}
										/>
										{workflow.status === 'Draft'
											? 'Publish first'
											: workflow.enabled
												? 'On'
												: 'Off'}
									</label>
								</td>
							</tr>
						{/each}
					</tbody>
				</table>
			</div>
			<p
				class="flex items-start gap-2 border-t border-dashed px-3 py-2.5 text-xs text-muted-foreground"
			>
				<IconInfoCircle class="mt-0.5 size-3.5 shrink-0" />
				Drafts never run. Publish a workflow to turn it on. After that, your edits wait in a draft until
				you publish them, so members keep getting the version that works.
			</p>
		{:else}
			<Empty.Root class="py-14">
				<Empty.Header>
					<Empty.Media variant="icon" class="rounded-full"><IconRoute /></Empty.Media>
					<Empty.Title>No workflows yet</Empty.Title>
					<Empty.Description>
						Start with a trigger, like a member joining or a schedule, then add what Wisp should do.
					</Empty.Description>
				</Empty.Header>
				<Empty.Content>
					<PixelButton onclick={() => (dialogOpen = true)}>New workflow</PixelButton>
				</Empty.Content>
			</Empty.Root>
		{/if}
	</Card.Root>
</div>

<NewWorkflowDialog bind:open={dialogOpen} {triggers} {creating} oncreate={create} />
