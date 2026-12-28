<?php
/**
 * The one place to log in: the box "Painel de controle" at the top of the left column, with the fields in it. The
 * account page keeps only the registration for visitors. The form is the one of OpenMU WP Connect
 * (includes/account.php there checks it, logs in and returns to the page it was sent from).
 *
 * @package OpenMU_Season2
 */

defined( 'ABSPATH' ) || exit;

/** Messages about the login itself: on the account page they appear in the box, not above the registration. */
const OPENMU_SEASON2_LOGIN_MESSAGES = array( 'login_failed', 'locked_out', 'session_expired', 'logged_out', 'logged_in', 'refreshed' );

/**
 * Whether a visitor who can log in sees the page.
 */
function openmu_season2_is_visitor(): bool {
	return function_exists( 'openmu_wp_connect_account_form_fields' ) && ! openmu_wp_connect_account_current();
}

/**
 * The code of the message of the last form, from the address; empty without one.
 */
function openmu_season2_login_message_code(): string {
	// phpcs:ignore WordPress.Security.NonceVerification.Recommended -- display only, and only known codes have a text.
	return isset( $_GET[ OPENMU_WP_CONNECT_ACCOUNT_MESSAGE_ARG ] ) ? sanitize_key( wp_unslash( $_GET[ OPENMU_WP_CONNECT_ACCOUNT_MESSAGE_ARG ] ) ) : '';
}

/**
 * The message of the last form as the box shows it. The account page shows the other ones itself, except that the box
 * repeats "registered", because the login is what comes next.
 */
function openmu_season2_login_message(): string {
	$code = openmu_season2_login_message_code();
	if ( '' === $code || ( is_page( 'account' ) && 'registered' !== $code && ! in_array( $code, OPENMU_SEASON2_LOGIN_MESSAGES, true ) ) ) {
		return '';
	}
	// "You are logged in" without a session: it has ended since.
	$code = in_array( $code, array( 'logged_in', 'refreshed' ), true ) ? 'session_expired' : $code;
	// phpcs:ignore WordPress.Security.NonceVerification.Recommended -- display only.
	$retry   = isset( $_GET[ OPENMU_WP_CONNECT_ACCOUNT_RETRY_ARG ] ) ? min( 60, absint( $_GET[ OPENMU_WP_CONNECT_ACCOUNT_RETRY_ARG ] ) ) : 0;
	$message = openmu_wp_connect_account_message( $code, $retry );
	if ( null === $message ) {
		return '';
	}
	$is_error = 'requirement' === $message[0];
	return '<p class="s2-login__message ' . ( $is_error ? 'is-error' : 'is-ok' ) . '" role="' . ( $is_error ? 'alert' : 'status' ) . '">' . esc_html( $message[1] ) . '</p>';
}

/**
 * The account box of the parent theme: for a visitor the login itself, for a player the same box with our title.
 *
 * @param string $content The rendered block.
 */
function openmu_season2_login_panel( string $content ): string {
	if ( ! openmu_season2_is_visitor() ) {
		return (string) preg_replace( '/(<h2[^>]*mu-window__title[^>]*>)[^<]*/', '$1Painel de controle', $content, 1 );
	}
	ob_start();
	openmu_wp_connect_account_form_fields( 'login' );
	$fields = (string) ob_get_clean();
	return '<section class="wp-block-group is-style-mu-window cls-account s2-login"><h2 class="wp-block-heading mu-window__title">Painel de controle</h2>'
		. openmu_season2_login_message()
		. '<form class="s2-login__form" method="post">' . $fields
		. '<input type="text" name="openmu_login_name" placeholder="Usuário" aria-label="Usuário" minlength="3" maxlength="10" required autocomplete="username" autocapitalize="none" spellcheck="false">'
		. '<input type="password" name="openmu_password" placeholder="Senha" aria-label="Senha" minlength="3" maxlength="20" required autocomplete="current-password">'
		. '<div class="s2-login__bottom"><a href="' . esc_url( home_url( '/account/' ) ) . '">Registrar-se</a><button type="submit" class="wp-element-button">Login</button></div>'
		. '</form></section>';
}
add_filter( 'render_block_openmu-classic/account', 'openmu_season2_login_panel' );

/**
 * The account page without its own login form (and without the messages which the box shows) for a visitor.
 *
 * @param string $content The rendered block.
 */
function openmu_season2_account_without_login( string $content ): string {
	if ( ! openmu_season2_is_visitor() || ! is_page( 'account' ) ) {
		return $content;
	}
	$content = (string) preg_replace( '~<form class="openmu-account__form"(?:(?!</form>).)*?value="login"(?:(?!</form>).)*</form>~s', '', $content, 1 );
	// The same word for the same thing as in the box.
	$content = str_replace( '>Login</label>', '>Usuário</label>', $content );
	if ( in_array( openmu_season2_login_message_code(), OPENMU_SEASON2_LOGIN_MESSAGES, true ) ) {
		$content = (string) preg_replace( '~<p class="openmu-account__message[^>]*>[^<]*</p>~', '', $content, 1 );
	}
	return $content;
}
add_filter( 'render_block_openmu/account', 'openmu_season2_account_without_login' );

/**
 * For a visitor the account page is the registration: in its title...
 *
 * @param string $content The rendered block.
 */
function openmu_season2_account_title( string $content ): string {
	return is_page( 'account' ) && openmu_season2_is_visitor() ? (string) preg_replace( '/>[^<]+</', '>Registrar-se<', $content, 1 ) : $content;
}
add_filter( 'render_block_core/post-title', 'openmu_season2_account_title' );

/**
 * ...and in the menu, where OpenMU WP Connect writes "Entrar" (priority 10).
 *
 * @param string $content The rendered block.
 */
function openmu_season2_account_menu_label( string $content ): string {
	return openmu_season2_is_visitor()
		? (string) preg_replace( '~(<a\s[^>]*href="' . preg_quote( esc_url( home_url( '/account/' ) ), '~' ) . '"[^>]*>)[^<]*~', '$1Registrar-se', $content )
		: $content;
}
add_filter( 'render_block_core/page-list', 'openmu_season2_account_menu_label', 20 );

/**
 * Lets the phone's layout show the login above the registration, where the left column is hidden otherwise.
 *
 * @param string[] $classes The classes of the body.
 * @return string[]
 */
function openmu_season2_account_body_class( array $classes ): array {
	if ( is_page( 'account' ) && openmu_season2_is_visitor() ) {
		$classes[] = 's2-register';
	}
	return $classes;
}
add_filter( 'body_class', 'openmu_season2_account_body_class' );
