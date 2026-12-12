<script lang="ts">
	import * as Table from '#lib/components/ui/table/index.ts';
	import { Badge } from '#lib/components/ui/badge/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import {
		createSvelteTable,
		FlexRender,
		renderComponent,
		renderSnippet
	} from '#lib/components/ui/data-table/index.ts';
	import SortHeader from './sort-header.svelte';

	import type { ApiKeyDto } from '#lib/api/v1/types.gen.ts';

	import {
		getCoreRowModel,
		getSortedRowModel,
		type ColumnDef,
		type SortingState
	} from '@tanstack/table-core';
	import { formatDate, formatRelative, isExpired } from '#lib/api-keys.ts';
	import { IconTrash } from '@tabler/icons-svelte';

	let { keys, ondelete }: { keys: ApiKeyDto[]; ondelete: (key: ApiKeyDto) => void } = $props();

	let sorting = $state<SortingState>([{ id: 'createdAt', desc: true }]);

	const time = (iso: string | null, fallback: number) => (iso ? Date.parse(iso) : fallback);

	const columns: ColumnDef<ApiKeyDto>[] = [
		{
			id: 'name',
			accessorFn: (k) => k.name.toLocaleLowerCase(),
			header: ({ column }) => renderComponent(SortHeader<ApiKeyDto>, { column, label: 'Name' }),
			cell: ({ row }) => renderSnippet(nameCell, row.original)
		},
		{
			id: 'prefix',
			header: 'Key',
			enableSorting: false,
			cell: ({ row }) => renderSnippet(prefixCell, row.original)
		},
		{
			id: 'createdAt',
			accessorFn: (k) => time(k.createdAt, 0),
			header: ({ column }) => renderComponent(SortHeader<ApiKeyDto>, { column, label: 'Created' }),
			cell: ({ row }) => formatDate(row.original.createdAt)
		},
		{
			id: 'lastUsedAt',
			accessorFn: (k) => time(k.lastUsedAt, -Infinity),
			header: ({ column }) =>
				renderComponent(SortHeader<ApiKeyDto>, { column, label: 'Last used' }),
			cell: ({ row }) => renderSnippet(lastUsedCell, row.original)
		},
		{
			id: 'expiresAt',
			accessorFn: (k) => time(k.expiresAt, Infinity),
			header: ({ column }) => renderComponent(SortHeader<ApiKeyDto>, { column, label: 'Expires' }),
			cell: ({ row }) => renderSnippet(expiresCell, row.original)
		},
		{
			id: 'actions',
			header: () => renderSnippet(actionsHeader, undefined),
			enableSorting: false,
			cell: ({ row }) => renderSnippet(actionsCell, row.original)
		}
	];

	const hidden: Record<string, string> = {
		createdAt: 'hidden lg:table-cell',
		lastUsedAt: 'hidden md:table-cell',
		expiresAt: 'hidden sm:table-cell'
	};

	const table = createSvelteTable({
		get data() {
			return keys;
		},
		columns,
		state: {
			get sorting() {
				return sorting;
			}
		},
		onSortingChange: (updater) => {
			sorting = typeof updater === 'function' ? updater(sorting) : updater;
		},
		sortDescFirst: false,
		getRowId: (k) => k.id,
		getCoreRowModel: getCoreRowModel(),
		getSortedRowModel: getSortedRowModel()
	});

	const ariaSort = (sorted: false | 'asc' | 'desc') =>
		sorted === 'asc' ? 'ascending' : sorted === 'desc' ? 'descending' : undefined;
</script>

{#snippet nameCell(key: ApiKeyDto)}
	<span class="block max-w-48 truncate font-medium" title={key.name}>{key.name}</span>
{/snippet}

{#snippet prefixCell(key: ApiKeyDto)}
	<code class="font-mono text-muted-foreground">{key.prefix}…</code>
{/snippet}

{#snippet lastUsedCell(key: ApiKeyDto)}
	{#if key.lastUsedAt}
		<time datetime={key.lastUsedAt} title={new Date(key.lastUsedAt).toLocaleString()}>
			{formatRelative(key.lastUsedAt)}
		</time>
	{:else}
		<span class="text-muted-foreground">Never</span>
	{/if}
{/snippet}

{#snippet expiresCell(key: ApiKeyDto)}
	{#if !key.expiresAt}
		<span class="text-muted-foreground">Never</span>
	{:else if isExpired(key)}
		<Badge variant="secondary">Expired</Badge>
	{:else}
		<time datetime={key.expiresAt}>{formatDate(key.expiresAt)}</time>
	{/if}
{/snippet}

{#snippet actionsHeader()}
	<span class="sr-only">Actions</span>
{/snippet}

{#snippet actionsCell(key: ApiKeyDto)}
	<div class="flex justify-end">
		<Button
			variant="ghost"
			size="icon-sm"
			aria-label="Delete {key.name}"
			onclick={() => ondelete(key)}
		>
			<IconTrash />
		</Button>
	</div>
{/snippet}

<Table.Root>
	<Table.Header>
		{#each table.getHeaderGroups() as headerGroup (headerGroup.id)}
			<Table.Row>
				{#each headerGroup.headers as header (header.id)}
					<Table.Head
						class={hidden[header.column.id]}
						aria-sort={ariaSort(header.column.getIsSorted())}
					>
						{#if !header.isPlaceholder}
							<FlexRender content={header.column.columnDef.header} context={header.getContext()} />
						{/if}
					</Table.Head>
				{/each}
			</Table.Row>
		{/each}
	</Table.Header>
	<Table.Body>
		{#each table.getRowModel().rows as row (row.id)}
			<Table.Row class={isExpired(row.original) ? 'text-muted-foreground' : undefined}>
				{#each row.getVisibleCells() as cell (cell.id)}
					<Table.Cell class={hidden[cell.column.id]}>
						<FlexRender content={cell.column.columnDef.cell} context={cell.getContext()} />
					</Table.Cell>
				{/each}
			</Table.Row>
		{/each}
	</Table.Body>
</Table.Root>
