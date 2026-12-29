<?php
/**
 * The bar at the bottom of the phone's screen, and the line icons it shares with the Download page.
 *
 * @package OpenMU_Season2
 */

defined( 'ABSPATH' ) || exit;

/**
 * A line icon, drawn in the colour of the text.
 *
 * @param string $name The name of the icon.
 */
function openmu_season2_icon( string $name ): string {
	$paths = array(
		'home'     => '<path d="M4 21V8l2-2V3h3v2h2V3h2v2h2V3h3v3l2 2v13h-6v-5a2 2 0 0 0-4 0v5z"/>',
		'ranking'  => '<path d="M3 8l4.5 4L12 4l4.5 8L21 8l-2 10H5z"/><path d="M5 21h14"/>',
		'download' => '<path d="M12 3v12M7 10.5l5 5 5-5M4 20h16"/>',
		'account'  => '<path d="M12 3l7 3v5c0 5-3 8-7 10-4-2-7-5-7-10V6z"/><circle cx="12" cy="10" r="2.2"/><path d="M8.5 16c.6-2 2-3 3.5-3s2.9 1 3.5 3"/>',
		'menu'     => '<path d="M4 6h16M4 12h16M4 18h16"/>',
		'android'  => '<rect x="6.5" y="2" width="11" height="20" rx="2"/><path d="M10.5 19h3"/>',
		'pc'       => '<rect x="2.5" y="4" width="19" height="12.5" rx="1"/><path d="M8 21h8M12 16.5V21"/>',
	);
	return '<svg class="s2-icon" viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">' . ( $paths[ $name ] ?? '' ) . '</svg>';
}

/**
 * The bar of the phone; the theme hides it on wider screens. "Menu" opens and closes the menu of the header.
 */
function openmu_season2_render_tab_bar(): string {
	wp_enqueue_script( 'openmu-season2-tab-bar' );
	$tabs = array(
		array( 'home', 'Início', '/', is_front_page() ),
		array( 'ranking', 'Ranking', '/ranking/', is_page( 'ranking' ) ),
		array( 'download', 'Baixar', '/download/', is_page( 'download' ) ),
		array( 'account', 'Conta', '/account/', is_page( 'account' ) ),
	);
	$html = '<nav class="s2-tabs" aria-label="Atalhos do celular">';
	foreach ( $tabs as list( $icon, $label, $path, $is_current ) ) {
		$html .= '<a class="s2-tabs__item s2-tabs__item--' . $icon . '" href="' . esc_url( home_url( $path ) ) . '"' . ( $is_current ? ' aria-current="page"' : '' ) . '>'
			. openmu_season2_icon( $icon ) . '<span>' . esc_html( $label ) . '</span></a>';
	}
	return $html . '<button class="s2-tabs__item" type="button" data-s2-menu aria-haspopup="dialog" aria-expanded="false">' . openmu_season2_icon( 'menu' ) . '<span>Menu</span></button></nav>';
}
