<script lang="ts">
	const repo = 'https://github.com/NullMonkeys/Wisp';

	const links = [
		{ text: 'Docs', href: 'https://wisp.docs.nullmonkeys.com' },
		{ text: 'GitHub', href: repo },
		{ text: 'Releases', href: `${repo}/releases` }
	];
</script>

<footer class="border-t">
	<div
		class="mx-auto flex w-full max-w-250 flex-wrap items-center justify-between gap-4 px-4 py-6 text-sm text-muted-foreground"
	>
		<span>MIT License</span>
		<nav class="flex gap-4">
			{#each links as link (link.href)}
				<a href={link.href} rel="external" class="hover:text-foreground">{link.text}</a>
			{/each}
		</nav>
	</div>
</footer>
