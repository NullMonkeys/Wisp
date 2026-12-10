export function guildAcronym(name: string) {
	return name
		.split(/\s+/)
		.map((word) => word[0])
		.join('')
		.slice(0, 3);
}
