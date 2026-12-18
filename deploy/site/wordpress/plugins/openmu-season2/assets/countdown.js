// Counts down to the opening of the server (block openmu-season2/countdown); the date stays visible without it.
( function () {
	document.querySelectorAll( '.s2-countdown[data-time]' ).forEach( function ( box ) {
		var end = parseInt( box.getAttribute( 'data-time' ), 10 ) * 1000;
		var cells = {};
		box.querySelectorAll( '[data-unit]' ).forEach( function ( cell ) {
			cells[ cell.getAttribute( 'data-unit' ) ] = cell;
		} );
		function pad( n ) {
			return n < 10 ? '0' + n : String( n );
		}
		function tick() {
			var left = Math.max( 0, Math.floor( ( end - Date.now() ) / 1000 ) );
			cells.d.textContent = pad( Math.floor( left / 86400 ) );
			cells.h.textContent = pad( Math.floor( left / 3600 ) % 24 );
			cells.m.textContent = pad( Math.floor( left / 60 ) % 60 );
			cells.s.textContent = pad( left % 60 );
			if ( left > 0 ) {
				setTimeout( tick, 1000 );
			}
		}
		tick();
	} );
} )();
