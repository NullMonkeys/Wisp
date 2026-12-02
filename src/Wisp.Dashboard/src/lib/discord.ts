const cdn = 'https://cdn.discordapp.com';

const extension = (hash: string) => (hash.startsWith('a_') ? 'gif' : 'png');

export function userAvatarUrl(id: string, hash: string | null | undefined, size = 64) {
	if (hash) return `${cdn}/avatars/${id}/${hash}.${extension(hash)}?size=${size}`;
	return `${cdn}/embed/avatars/${(BigInt(id) >> 22n) % 6n}.png`;
}

export function guildIconUrl(id: string, hash: string | null | undefined, size = 96) {
	return hash ? `${cdn}/icons/${id}/${hash}.${extension(hash)}?size=${size}` : undefined;
}

export function guildAcronym(name: string) {
	return name
		.split(/\s+/)
		.map((word) => word[0])
		.join('')
		.slice(0, 3);
}
