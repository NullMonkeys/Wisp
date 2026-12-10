import { prefersReducedMotion } from 'svelte/motion';
import { crossfade, scale, type TransitionConfig } from 'svelte/transition';
import { cubicOut } from 'svelte/easing';

/** a duration that drops to 0 when the user asks for reduced motion */
export const ms = (duration: number) => (prefersReducedMotion.current ? 0 : duration);

/** a new row lights up briefly, the way Discord highlights a new channel */
export function flash(_node: Element, { duration = 1200 } = {}): TransitionConfig {
	return {
		duration: ms(duration),
		css: (t) =>
			`background-color: color-mix(in oklch, var(--foreground) ${(1 - t) * 8}%, transparent)`
	};
}

// a member who moves between channels flies from one to the other; anyone else pops in or out
const [send, receive] = crossfade({
	duration: () => ms(400),
	easing: cubicOut,
	fallback: (node) => scale(node, { start: 0.8, duration: ms(200), easing: cubicOut })
});

export const memberIn = receive;

/** like `send`, but takes the chip out of the flow so the others close the gap right away */
export function memberOut(node: HTMLElement, params: { key: string }) {
	const transition = send(node, params);
	leaveFlow(node);
	return transition;
}

/** scales in from slightly smaller, for small things like avatars */
export const pop = (node: Element) =>
	scale(node, { start: 0.6, duration: ms(200), easing: cubicOut });

/** `pop` in reverse, out of the flow so the others (with `animate:flip`) slide over at once */
export function popOut(node: HTMLElement) {
	const transition = pop(node);
	leaveFlow(node);
	return transition;
}

// pins a leaving element where it is; its parent must be positioned
function leaveFlow(node: HTMLElement) {
	const { offsetLeft, offsetTop, offsetWidth } = node;
	Object.assign(node.style, {
		position: 'absolute',
		left: `${offsetLeft}px`,
		top: `${offsetTop}px`,
		width: `${offsetWidth}px`,
		// offsets already include margins (like -space-x), so don't apply them twice
		margin: '0'
	});
}
