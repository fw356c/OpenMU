<?php
/**
 * MU Season 2 Dark: a child theme of OpenMU Classic. Its stylesheet comes after the parent's and restyles the
 * windows, the top bar and the portal; the templates place the blocks of OpenMU WP Connect and OpenMU Season 2.
 *
 * @package OpenMU_Season2_Theme
 */

defined( 'ABSPATH' ) || exit;

/**
 * The stylesheet of the child theme, after the parent's.
 */
function openmu_season2_theme_assets(): void {
	$version = wp_get_theme()->get( 'Version' );
	wp_enqueue_style( 'openmu-season2-theme', get_stylesheet_directory_uri() . '/assets/css/season2.css', array( 'openmu-classic' ), $version );
}
add_action( 'wp_enqueue_scripts', 'openmu_season2_theme_assets', 30 );

/**
 * The editor looks like the site.
 */
function openmu_season2_theme_setup(): void {
	add_editor_style( 'assets/css/season2.css' );
}
add_action( 'after_setup_theme', 'openmu_season2_theme_setup', 20 );
