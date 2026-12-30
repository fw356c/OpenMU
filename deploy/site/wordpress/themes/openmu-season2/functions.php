<?php
/**
 * MU Season 2 Dark: a child theme of OpenMU Classic. Its stylesheet comes after the parent's and restyles the
 * windows, the header and the portal; the templates place the blocks of OpenMU WP Connect and OpenMU Season 2.
 *
 * Skin: when the images of the owner's licensed site template are in uploads/openmu-season2-skin (install-site.sh
 * puts them there from the template's zip; they are not part of this repository), skin.css dresses the page with
 * them: header art with ice and embers in the air (header.js), box titles, buttons and the castle frame.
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
 * The address of a picture of the server's own brand (logo.webp, icon.png, touch-icon.png), or empty when it is not
 * installed. They belong to the owner and are not part of this repository: install-site.sh puts them into
 * uploads/openmu-season2-brand from a zip.
 *
 * @param string $file The file name.
 */
function openmu_season2_theme_brand( string $file ): string {
	$uploads = wp_upload_dir( null, false );
	$path    = $uploads['basedir'] . '/openmu-season2-brand/' . $file;
	return is_file( $path ) ? $uploads['baseurl'] . '/openmu-season2-brand/' . $file . '?v=' . filemtime( $path ) : '';
}

/**
 * The logo in the header instead of the written name, which stays as its text for screen readers.
 *
 * @param string $content The rendered block.
 * @param array  $block   The block.
 */
function openmu_season2_theme_logo( string $content, array $block ): string {
	$logo = openmu_season2_theme_brand( 'logo.webp' );
	if ( '' === $logo || ! str_contains( (string) ( $block['attrs']['className'] ?? '' ), 's2-header__title' ) ) {
		return $content;
	}
	// The span carries the light over the logo (brand.css), cut by the logo itself.
	$image = '<span class="s2-logo-light" style="--s2-logo:url(' . esc_url( $logo ) . ')"><img class="s2-logo" src="' . esc_url( $logo ) . '" alt="' . esc_attr( get_bloginfo( 'name' ) ) . '" width="960" height="520" fetchpriority="high"></span>';
	return (string) preg_replace_callback( '~(<a\b[^>]*>).*?(</a>)~s', static fn( array $m ): string => $m[1] . $image . $m[2], $content, 1 );
}
add_filter( 'render_block_core/site-title', 'openmu_season2_theme_logo', 10, 2 );

/**
 * The icon of the browser's tab, unless one is chosen in WordPress.
 */
function openmu_season2_theme_icon(): void {
	$icon = openmu_season2_theme_brand( 'icon.png' );
	if ( '' === $icon || has_site_icon() ) {
		return;
	}
	echo '<link rel="icon" href="' . esc_url( $icon ) . '" sizes="192x192" type="image/png">' . "\n";
	$touch = openmu_season2_theme_brand( 'touch-icon.png' );
	if ( '' !== $touch ) {
		echo '<link rel="apple-touch-icon" href="' . esc_url( $touch ) . '">' . "\n";
	}
}
add_action( 'wp_head', 'openmu_season2_theme_icon' );

/**
 * Without the icon of the parent theme next to ours: browsers would take that one. The parent's functions.php runs
 * after this file, so its hooks can be removed only later.
 */
function openmu_season2_theme_no_parent_icon(): void {
	if ( '' !== openmu_season2_theme_brand( 'icon.png' ) ) {
		remove_action( 'wp_head', 'openmu_classic_default_icon' );
	}
}
add_action( 'after_setup_theme', 'openmu_season2_theme_no_parent_icon', 20 );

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
		wp_enqueue_script( 'openmu-season2-header', get_stylesheet_directory_uri() . '/assets/js/header.js', array(), $version, array( 'strategy' => 'defer' ) );
	}
	// After the skin: on a phone, held either way, the page has its own layout.
	wp_enqueue_style( 'openmu-season2-phone', $uri . 'phone.css', array( 'openmu-season2-theme' ), $version, '(max-width: 760px), (max-height: 500px) and (pointer: coarse)' );
	if ( '' !== openmu_season2_theme_brand( 'logo.webp' ) ) {
		wp_enqueue_style( 'openmu-season2-brand', $uri . 'brand.css', array( 'openmu-season2-phone' ), $version );
	}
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
