// "Menu" of the phone's bar opens and closes the menu of the header (the core navigation block).
( () => {
	const tab = document.querySelector( '[data-s2-menu]' );
	const menu = document.querySelector( '.s2-nav .wp-block-navigation__responsive-container' );
	if ( ! tab || ! menu ) {
		return;
	}

	const isOpen = () => menu.classList.contains( 'is-menu-open' );
	let wasOpen = false;
	// Pressing the tab takes the focus out of the menu, which closes it before the click arrives.
	tab.addEventListener( 'pointerdown', () => { wasOpen = isOpen(); } );
	tab.addEventListener( 'click', ( event ) => {
		// A key press has no pointerdown before it.
		const shouldClose = 0 === event.detail ? isOpen() : wasOpen;
		if ( shouldClose === isOpen() ) {
			document.querySelector( shouldClose ? '.s2-nav .wp-block-navigation__responsive-container-close' : '.s2-nav .wp-block-navigation__responsive-container-open' )?.click();
		}
	} );
	new MutationObserver( () => tab.setAttribute( 'aria-expanded', String( isOpen() ) ) ).observe( menu, { attributeFilter: [ 'class' ] } );
} )();
