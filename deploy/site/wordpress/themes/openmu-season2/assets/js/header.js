/* The air of the header's art: flakes of ice come down on the side of the blue heroes, embers go up on the side of
 * the red one, and the magic in the wizard's hand breathes. Only loaded with the skin (functions.php). Stands still
 * when the header is out of sight, the tab is in the background or the visitor asked for less motion. */
( () => {
	const top = document.querySelector( '.s2-header__top' );
	const calm = matchMedia( '(prefers-reduced-motion: reduce)' );
	if ( ! top ) {
		return;
	}
	const canvas = document.createElement( 'canvas' );
	canvas.className = 's2-air';
	canvas.setAttribute( 'aria-hidden', 'true' );
	top.append( canvas );
	const ctx = canvas.getContext( '2d' );
	const rand = ( a, b ) => a + Math.random() * ( b - a );

	// A soft dot drawn once and stamped: much cheaper than a blur for each particle.
	const dot = ( core, halo ) => {
		const c = document.createElement( 'canvas' );
		c.width = c.height = 32;
		const g = c.getContext( '2d' );
		const fill = g.createRadialGradient( 16, 16, 0, 16, 16, 16 );
		fill.addColorStop( 0, `rgb(${ core } / 1)` );
		fill.addColorStop( 0.25, `rgb(${ halo } / 0.7)` );
		fill.addColorStop( 1, `rgb(${ halo } / 0)` );
		g.fillStyle = fill;
		g.fillRect( 0, 0, 32, 32 );
		return c;
	};
	const ice = dot( '240 250 255', '150 205 240' );
	const ember = dot( '255 236 200', '255 96 40' );

	let w = 0, h = 0, bits = [], frame = 0, last = 0, seen = true;

	const spawn = ( bit, anywhere ) => {
		const near = Math.random() < 0.2;
		bit.size = near ? rand( 9, 14 ) : rand( 3, 7 );
		bit.age = anywhere ? rand( 0, 6 ) : 0;
		bit.sway = rand( 0, 6.28 );
		if ( bit.cold ) {
			bit.x = rand( -0.02, 0.46 ) * w;
			bit.y = anywhere ? rand( 0, h ) : -10;
			bit.vx = rand( 4, 14 );
			bit.vy = near ? rand( 26, 38 ) : rand( 12, 24 );
			bit.life = 99;
			bit.alpha = near ? 0.45 : rand( 0.35, 0.8 );
		} else {
			bit.x = rand( 0.54, 1.02 ) * w;
			bit.y = anywhere ? rand( 0, h ) : h + 8;
			bit.vx = rand( -16, -2 );
			bit.vy = near ? rand( -58, -40 ) : rand( -40, -18 );
			bit.life = rand( 5, 11 );
			bit.alpha = near ? 0.55 : rand( 0.5, 0.95 );
		}
		return bit;
	};

	const resize = () => {
		const scale = Math.min( devicePixelRatio || 1, 1.5 );
		if ( top.clientWidth === w && top.clientHeight === h ) {
			return;
		}
		w = top.clientWidth;
		h = top.clientHeight;
		canvas.width = w * scale;
		canvas.height = h * scale;
		ctx.setTransform( scale, 0, 0, scale, 0, 0 );
		const count = Math.round( Math.min( 56, Math.max( 18, w / 32 ) ) );
		bits = Array.from( { length: count }, ( _, i ) => spawn( { cold: i % 2 === 0 }, true ) );
	};

	const draw = ( now ) => {
		frame = requestAnimationFrame( draw );
		const dt = Math.min( ( now - last ) / 1000, 0.05 );
		last = now;
		const t = now / 1000;
		ctx.clearRect( 0, 0, w, h );
		ctx.globalCompositeOperation = 'lighter';
		// The orb of the art, which is centred: 618px left of the middle. Phones show another cut of it.
		if ( w > 760 ) {
			const breath = 0.5 + 0.5 * Math.sin( t * 1.1 );
			const r = 120 + 22 * breath;
			ctx.globalAlpha = 0.1 + 0.22 * breath;
			ctx.drawImage( ice, w / 2 - 618 - r, 318 - r, r * 2, r * 2 );
		}
		for ( const b of bits ) {
			b.age += dt;
			b.x += ( b.vx + Math.sin( t * 0.9 + b.sway ) * 9 ) * dt;
			b.y += b.vy * dt;
			if ( b.age > b.life || b.y > h + 12 || b.y < -12 ) {
				spawn( b, false );
			}
			const flicker = b.cold ? 1 : 0.75 + 0.25 * Math.sin( t * 7 + b.sway );
			ctx.globalAlpha = b.alpha * flicker * Math.min( 1, b.age, b.life - b.age );
			ctx.drawImage( b.cold ? ice : ember, b.x - b.size / 2, b.y - b.size / 2, b.size, b.size );
		}
	};

	const update = () => {
		cancelAnimationFrame( frame );
		if ( calm.matches ) {
			ctx.clearRect( 0, 0, w, h );
		} else if ( seen && ! document.hidden ) {
			last = performance.now();
			frame = requestAnimationFrame( draw );
		}
	};
	new ResizeObserver( resize ).observe( top );
	resize();
	new IntersectionObserver( ( [ entry ] ) => {
		seen = entry.isIntersecting;
		update();
	} ).observe( top );
	document.addEventListener( 'visibilitychange', update );
	calm.addEventListener( 'change', update );
} )();
