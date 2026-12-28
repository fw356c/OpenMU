<?php
/**
 * MU Season 2 Dark: a child theme of OpenMU Classic. Its stylesheet comes after the parent's and restyles the
 * windows, the header and the portal; the templates place the blocks of OpenMU WP Connect and OpenMU Season 2.
 *
 * Skin: when the images of the owner's licensed site template are in uploads/openmu-season2-skin (install-site.sh
 * puts them there from the template's zip; they are not part of this repository), skin.css dresses the page with
 * them: header art, menu icons, box titles, shortcut banners and the castle frame.
 *
 * @package OpenMU_Season2_Theme
 */

defined( 'ABSPATH' ) || exit;

/**
 * Whether the images of the skin are installed.
 */
function openmu_season2_theme_has_skin(): bool {
	static $has = null;
	if ( null === $has ) {
		$has = is_dir( wp_upload_dir( null, false )['basedir'] . '/openmu-season2-skin/bb-images' );
	}
	return $has;
}

/**
 * The stylesheets of the child theme, after the parent's; skin.css only with the images of the skin.
 */
function openmu_season2_theme_assets(): void {
	$version = wp_get_theme()->get( 'Version' );
	$uri     = get_stylesheet_directory_uri() . '/assets/css/';
	wp_enqueue_style( 'openmu-season2-theme', $uri . 'season2.css', array( 'openmu-classic' ), $version );
	if ( openmu_season2_theme_has_skin() ) {
		// skin.css finds the images relative to itself, in wp-content/uploads/openmu-season2-skin.
		wp_enqueue_style( 'openmu-season2-skin', $uri . 'skin.css', array( 'openmu-season2-theme' ), $version );
	}
	// After the skin: on a phone, held either way, the page has its own layout.
	wp_enqueue_style( 'openmu-season2-phone', $uri . 'phone.css', array( 'openmu-season2-theme' ), $version, '(max-width: 760px), (max-height: 500px) and (pointer: coarse)' );
}
add_action( 'wp_enqueue_scripts', 'openmu_season2_theme_assets', 30 );

/**
 * Marks the body when the skin is installed.
 *
 * @param string[] $classes The classes of the body.
 * @return string[]
 */
function openmu_season2_theme_body_class( array $classes ): array {
	if ( openmu_season2_theme_has_skin() ) {
		$classes[] = 's2-skin';
	}
	return $classes;
}
add_filter( 'body_class', 'openmu_season2_theme_body_class' );

/**
 * The editor looks like the site.
 */
function openmu_season2_theme_setup(): void {
	add_editor_style( 'assets/css/season2.css' );
}
add_action( 'after_setup_theme', 'openmu_season2_theme_setup', 20 );
