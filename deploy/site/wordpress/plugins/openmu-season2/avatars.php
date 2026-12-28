<?php
/**
 * Avatars of the characters: the player uploads a picture for a character on the account page, the game server
 * publishes it right away (an operator can remove it in the admin panel), and the site shows it next to the
 * character in the ranking, the character view and the staff box; the game client shows the same picture.
 *
 * The pictures are read at <site>/api/avatar/<character name>: nginx of the site (install-site.sh) passes only this
 * path to the admin panel of the game server, which stays private. Without an avatar the answer is 404 and the site
 * shows the initial of the character instead. The upload goes from WordPress to the panel with the key of the site
 * (function "Avatars" of the key) and the login name of the player's session: the panel checks that the character
 * belongs to the account, takes PNG, JPEG or WebP up to 2 MB, cuts out the chosen square and stores 128x128 pixels.
 *
 * @package OpenMU_Season2
 */

defined( 'ABSPATH' ) || exit;

/** Largest picture the panel takes, in bytes (2 MiB). */
const OPENMU_SEASON2_AVATAR_MAX_BYTES = 2097152;

/** Option with the entity tags of the avatars uploaded through this site, so that pages show a new one at once. */
const OPENMU_SEASON2_AVATAR_VERSIONS = 'openmu_season2_avatar_versions';

/** Query parameter of the message after an upload or removal. */
const OPENMU_SEASON2_AVATAR_MESSAGE_ARG = 's2_avatar';

/**
 * The address of the avatar of a character on this site. A version is added for avatars which were changed through
 * this site, so that browsers and the page cache don't show the previous picture.
 *
 * @param string $name The name of the character.
 */
function openmu_season2_avatar_url( string $name ): string {
	$url      = home_url( '/api/avatar/' . rawurlencode( $name ) );
	$versions = get_option( OPENMU_SEASON2_AVATAR_VERSIONS, array() );
	$key      = strtolower( $name );
	if ( is_array( $versions ) && isset( $versions[ $key ] ) && is_string( $versions[ $key ] ) ) {
		$url = add_query_arg( 'v', rawurlencode( $versions[ $key ] ), $url );
	}
	return $url;
}

/**
 * Remembers that the avatar of a character changed, see openmu_season2_avatar_url().
 *
 * @param string $name    The name of the character.
 * @param string $version The entity tag of the new avatar, or anything new after a removal.
 */
function openmu_season2_avatar_changed( string $name, string $version ): void {
	$versions = get_option( OPENMU_SEASON2_AVATAR_VERSIONS, array() );
	$versions = is_array( $versions ) ? $versions : array();
	unset( $versions[ strtolower( $name ) ] );
	$versions[ strtolower( $name ) ] = substr( preg_replace( '/[^A-Za-z0-9]/', '', $version ), 0, 32 );
	// The newest 500 are enough: older avatars are out of every cache by now.
	update_option( OPENMU_SEASON2_AVATAR_VERSIONS, array_slice( $versions, -500, null, true ), false );
}

/**
 * Markup of the avatar of a character: the picture, and the initial of the name behind it, which stays when the
 * character has no avatar (the picture removes itself when it can't be loaded).
 *
 * @param string $name  The name of the character.
 * @param int    $size  Width and height in pixels.
 * @param string $class An extra class.
 */
function openmu_season2_avatar( string $name, int $size = 24, string $class = '' ): string {
	if ( '' === $name ) {
		return '';
	}
	wp_enqueue_style( 'openmu-season2-avatars' );
	$initial = function_exists( 'mb_substr' ) ? mb_strtoupper( mb_substr( $name, 0, 1 ) ) : strtoupper( substr( $name, 0, 1 ) );
	return sprintf(
		'<span class="s2-avatar %1$s" style="width:%2$dpx;height:%2$dpx;font-size:%3$dpx" data-initial="%4$s" aria-hidden="true"><img src="%5$s" alt="" width="%2$d" height="%2$d" loading="lazy" decoding="async" onerror="this.remove()"></span>',
		esc_attr( $class ),
		$size,
		max( 10, (int) round( $size * 0.5 ) ),
		esc_attr( $initial ),
		esc_url( openmu_season2_avatar_url( $name ) )
	);
}

/**
 * Puts the avatars into the blocks of OpenMU WP Connect: before each character link of the ranking and of the
 * character list of the account, and into the portrait of the character view (armory and account).
 *
 * @param string $content The rendered block.
 * @param array  $block   The block.
 */
function openmu_season2_avatar_render_block( string $content, array $block ): string {
	$name = (string) ( $block['blockName'] ?? '' );
	if ( ! in_array( $name, array( 'openmu/ranking', 'openmu/armory', 'openmu/account' ), true ) || '' === $content ) {
		return $content;
	}
	// Links to a character: ?character=<name> (armory) or ?openmu_character=<name> (account).
	$content = (string) preg_replace_callback(
		'/(<a\s[^>]*href="[^"]*[?&;](?:openmu_)?character=([^"&#]+)[^"]*"[^>]*>)(?!<span class="s2-avatar)/',
		static fn( array $m ): string => $m[1] . openmu_season2_avatar( rawurldecode( html_entity_decode( $m[2] ) ), 22, 's2-avatar--inline' ),
		$content
	);
	// In the character view it goes into the corner of the portrait: the title bar with the name is too low for it.
	return (string) preg_replace_callback(
		'/(<h[1-6][^>]*class="[^"]*openmu-cv__name[^"]*"[^>]*>)([^<]+)(<\/h[1-6]>\s*<div class="openmu-cv__portrait[^>]*>)/',
		static fn( array $m ): string => $m[0] . openmu_season2_avatar( html_entity_decode( trim( $m[2] ) ), 64, 's2-avatar--large' ),
		$content
	);
}
add_filter( 'render_block', 'openmu_season2_avatar_render_block', 10, 2 );

/**
 * The texts of the messages after an upload or a removal.
 *
 * @param string $code The code of the message.
 * @return array{0: string, 1: string}|null The kind (ok or error) and the text.
 */
function openmu_season2_avatar_message( string $code ): ?array {
	$messages = array(
		'saved'           => array( 'ok', 'Avatar enviado! Ele já aparece no site e no jogo (no jogo, pode levar alguns minutos).' ),
		'removed'         => array( 'ok', 'Avatar removido.' ),
		'invalid'         => array( 'error', 'Não consegui usar essa imagem. Envie um PNG, JPG ou WebP de até 4096x4096 pixels.' ),
		'too_large'       => array( 'error', 'A imagem passa de 2 MB. Envie uma menor.' ),
		'no_file'         => array( 'error', 'Escolha uma imagem primeiro.' ),
		'not_found'       => array( 'error', 'Esse personagem não é da sua conta.' ),
		'limited'         => array( 'error', 'Você já enviou 10 avatares na última hora. Tente de novo mais tarde.' ),
		'not_allowed'     => array( 'error', 'O envio de avatares não está liberado para o site no servidor (função "Avatars" da chave da API).' ),
		'unavailable'     => array( 'error', 'O servidor do jogo não respondeu. Tente de novo daqui a pouco.' ),
		'session_expired' => array( 'error', 'Sua sessão no site terminou. Entre de novo.' ),
		'expired_form'    => array( 'error', 'O formulário expirou. Tente de novo.' ),
	);
	return $messages[ $code ] ?? null;
}

/**
 * Redirects back to the avatar section of the page with a message (POST-redirect-GET).
 *
 * @param string $code The code of the message.
 */
function openmu_season2_avatar_redirect( string $code ): never {
	$host    = isset( $_SERVER['HTTP_HOST'] ) ? sanitize_text_field( wp_unslash( $_SERVER['HTTP_HOST'] ) ) : '';
	$uri     = isset( $_SERVER['REQUEST_URI'] ) ? esc_url_raw( wp_unslash( $_SERVER['REQUEST_URI'] ) ) : '/';
	$current = wp_validate_redirect( ( is_ssl() ? 'https://' : 'http://' ) . $host . $uri, home_url( '/' ) );
	$target  = add_query_arg( OPENMU_SEASON2_AVATAR_MESSAGE_ARG, $code, remove_query_arg( OPENMU_SEASON2_AVATAR_MESSAGE_ARG, $current ) );
	wp_safe_redirect( $target . '#s2-avatar', 303 );
	exit;
}

/**
 * Sends a request for the avatar of a character to the website API of the panel.
 *
 * @param string      $method    PUT or DELETE.
 * @param string      $login     The login name of the session.
 * @param string      $character The name of the character.
 * @param string|null $body      The picture, for PUT.
 * @param string      $mime      The type of the picture.
 * @param array       $crop      The square: x, y and size, or empty.
 * @return array{code: int, data: mixed}
 */
function openmu_season2_avatar_request( string $method, string $login, string $character, ?string $body = null, string $mime = '', array $crop = array() ): array {
	$base = function_exists( 'openmu_wp_connect_api_url' ) ? rtrim( openmu_wp_connect_api_url(), '/' ) : '';
	$key  = function_exists( 'openmu_wp_connect_api_key' ) ? openmu_wp_connect_api_key() : '';
	if ( '' === $base || '' === $key ) {
		return array( 'code' => 0, 'data' => null );
	}
	$url  = $base . '/api/website/accounts/' . rawurlencode( $login ) . '/characters/' . rawurlencode( $character ) . '/avatar';
	$url  = $crop ? add_query_arg( $crop, $url ) : $url;
	$args = array(
		'method'  => $method,
		'timeout' => 20,
		'headers' => array(
			'X-Api-Key' => $key,
			'Accept'    => 'application/json',
		),
	);
	if ( null !== $body ) {
		$args['headers']['Content-Type'] = $mime;
		$args['body']                    = $body;
	}
	$response = wp_remote_request( $url, $args );
	if ( is_wp_error( $response ) ) {
		return array( 'code' => 0, 'data' => null );
	}
	return array(
		'code' => (int) wp_remote_retrieve_response_code( $response ),
		'data' => json_decode( (string) wp_remote_retrieve_body( $response ), true ),
	);
}

/**
 * Handles the avatar form of the account page: upload or removal for a character of the logged-in account.
 */
function openmu_season2_avatar_handle_form(): void {
	// phpcs:ignore WordPress.Security.NonceVerification.Missing -- the nonce is checked below.
	if ( ! isset( $_SERVER['REQUEST_METHOD'] ) || 'POST' !== $_SERVER['REQUEST_METHOD'] || empty( $_POST['openmu_season2_action'] ) ) {
		return;
	}
	$action = sanitize_key( wp_unslash( $_POST['openmu_season2_action'] ) ); // phpcs:ignore WordPress.Security.NonceVerification.Missing -- checked below.
	if ( ! in_array( $action, array( 'avatar_upload', 'avatar_delete' ), true ) || ! function_exists( 'openmu_wp_connect_account_current' ) ) {
		return;
	}
	// Nonces of visitors who are not WordPress users are the same for everyone; the origin check of OpenMU WP Connect
	// keeps other sites from posting the form with the visitor's session.
	if ( function_exists( 'openmu_wp_connect_account_same_origin' ) && ! openmu_wp_connect_account_same_origin() ) {
		openmu_season2_avatar_redirect( 'expired_form' );
	}
	$nonce = isset( $_POST['openmu_season2_nonce'] ) ? sanitize_text_field( wp_unslash( $_POST['openmu_season2_nonce'] ) ) : '';
	if ( ! wp_verify_nonce( $nonce, 'openmu_season2_avatar' ) ) {
		openmu_season2_avatar_redirect( 'expired_form' );
	}
	$account = openmu_wp_connect_account_current();
	if ( ! is_array( $account ) ) {
		openmu_season2_avatar_redirect( 'session_expired' );
	}
	$character = isset( $_POST['s2_character'] ) ? sanitize_text_field( wp_unslash( $_POST['s2_character'] ) ) : '';
	$names     = array_map( static fn( $c ) => (string) ( $c['name'] ?? '' ), (array) ( $account['characters'] ?? array() ) );
	if ( '' === $character || ! in_array( $character, $names, true ) ) {
		openmu_season2_avatar_redirect( 'not_found' );
	}

	if ( 'avatar_delete' === $action ) {
		$answer = openmu_season2_avatar_request( 'DELETE', (string) $account['loginName'], $character );
		if ( 204 === $answer['code'] ) {
			openmu_season2_avatar_changed( $character, 'r' . time() );
		}
		openmu_season2_avatar_redirect( openmu_season2_avatar_code( $answer['code'], 'removed' ) );
	}

	// phpcs:ignore WordPress.Security.ValidatedSanitizedInput.InputNotSanitized -- a file upload; checked below.
	$file = $_FILES['s2_avatar'] ?? null;
	if ( ! is_array( $file ) || UPLOAD_ERR_NO_FILE === ( $file['error'] ?? UPLOAD_ERR_NO_FILE ) ) {
		openmu_season2_avatar_redirect( 'no_file' );
	}
	if ( in_array( $file['error'], array( UPLOAD_ERR_INI_SIZE, UPLOAD_ERR_FORM_SIZE ), true ) || (int) $file['size'] > OPENMU_SEASON2_AVATAR_MAX_BYTES ) {
		openmu_season2_avatar_redirect( 'too_large' );
	}
	if ( UPLOAD_ERR_OK !== $file['error'] || ! is_uploaded_file( (string) $file['tmp_name'] ) ) {
		openmu_season2_avatar_redirect( 'invalid' );
	}
	// The panel decodes and checks the picture itself; here only the type is guessed for the request.
	$info = @getimagesize( (string) $file['tmp_name'] ); // phpcs:ignore WordPress.PHP.NoSilencedErrors.Discouraged -- not a picture gives a warning.
	$mime = is_array( $info ) ? (string) ( $info['mime'] ?? '' ) : '';
	if ( ! in_array( $mime, array( 'image/png', 'image/jpeg', 'image/webp' ), true ) ) {
		openmu_season2_avatar_redirect( 'invalid' );
	}
	$crop = array();
	foreach ( array( 'x', 'y', 'size' ) as $field ) {
		$value = isset( $_POST[ 's2_crop_' . $field ] ) ? sanitize_text_field( wp_unslash( $_POST[ 's2_crop_' . $field ] ) ) : '';
		if ( ctype_digit( $value ) ) {
			$crop[ $field ] = (int) $value;
		}
	}
	if ( count( $crop ) !== 3 || $crop['size'] < 1 ) {
		$crop = array(); // The panel takes the square around the centre.
	}
	$answer = openmu_season2_avatar_request( 'PUT', (string) $account['loginName'], $character, (string) file_get_contents( (string) $file['tmp_name'] ), $mime, $crop ); // phpcs:ignore WordPress.WP.AlternativeFunctions.file_get_contents_file_get_contents -- a local upload.
	if ( 200 === $answer['code'] ) {
		openmu_season2_avatar_changed( $character, is_array( $answer['data'] ) ? (string) ( $answer['data']['etag'] ?? time() ) : (string) time() );
	}
	openmu_season2_avatar_redirect( openmu_season2_avatar_code( $answer['code'], 'saved' ) );
}
add_action( 'template_redirect', 'openmu_season2_avatar_handle_form', 4 );

/**
 * The message code of an answer of the panel.
 *
 * @param int    $code    The HTTP status code.
 * @param string $success The code of a success.
 */
function openmu_season2_avatar_code( int $code, string $success ): string {
	return match ( $code ) {
		200, 204 => $success,
		400      => 'invalid',
		403      => 'not_allowed',
		404      => 'not_found',
		413      => 'too_large',
		429      => 'limited',
		default  => 'unavailable',
	};
}

/**
 * The avatar section of the account page: the characters with their avatars, the choice of a character and a
 * picture, the round preview where the player places the picture, and the buttons to send and to remove.
 */
function openmu_season2_avatar_panel(): string {
	$account = function_exists( 'openmu_wp_connect_account_current' ) ? openmu_wp_connect_account_current() : null;
	if ( ! is_array( $account ) || empty( $account['characters'] ) ) {
		return '';
	}
	wp_enqueue_style( 'openmu-season2-avatars' );
	wp_enqueue_script( 'openmu-season2-avatars' );

	$code    = isset( $_GET[ OPENMU_SEASON2_AVATAR_MESSAGE_ARG ] ) ? sanitize_key( wp_unslash( $_GET[ OPENMU_SEASON2_AVATAR_MESSAGE_ARG ] ) ) : ''; // phpcs:ignore WordPress.Security.NonceVerification.Recommended -- display only.
	$message = '' !== $code ? openmu_season2_avatar_message( $code ) : null;

	$html = '<section class="s2-avatar-panel" id="s2-avatar"><h2 class="s2-avatar-panel__title">Avatar</h2>';
	if ( $message ) {
		$html .= '<p class="s2-avatar-panel__message is-' . esc_attr( $message[0] ) . '" role="' . ( 'error' === $message[0] ? 'alert' : 'status' ) . '">' . esc_html( $message[1] ) . '</p>';
	}
	$html .= '<p class="s2-avatar-panel__intro">Escolha uma imagem para cada personagem: ela aparece no ranking, no perfil do personagem e no jogo.</p>';
	$html .= '<ul class="s2-avatar-panel__characters">';
	foreach ( (array) $account['characters'] as $character ) {
		$name  = (string) ( $character['name'] ?? '' );
		$html .= '<li>' . openmu_season2_avatar( $name, 48 ) . '<span>' . esc_html( $name ) . '</span></li>';
	}
	$html .= '</ul>';

	$html .= '<form class="s2-avatar-form" method="post" enctype="multipart/form-data" data-max-bytes="' . OPENMU_SEASON2_AVATAR_MAX_BYTES . '">';
	$html .= '<input type="hidden" name="openmu_season2_nonce" value="' . esc_attr( wp_create_nonce( 'openmu_season2_avatar' ) ) . '">';
	$html .= '<p><label for="s2-avatar-character">Personagem</label><select id="s2-avatar-character" name="s2_character" required>';
	foreach ( (array) $account['characters'] as $character ) {
		$name  = (string) ( $character['name'] ?? '' );
		$html .= '<option value="' . esc_attr( $name ) . '">' . esc_html( $name ) . '</option>';
	}
	$html .= '</select></p>';
	$html .= '<p><label for="s2-avatar-file">Imagem</label><input id="s2-avatar-file" type="file" name="s2_avatar" accept="image/png,image/jpeg,image/webp"></p>';
	$html .= '<div class="s2-avatar-crop" hidden><canvas class="s2-avatar-crop__canvas" width="256" height="256" aria-label="Prévia do avatar"></canvas>'
		. '<label class="s2-avatar-crop__zoom">Zoom <input type="range" min="1" max="4" step="0.01" value="1"></label>'
		. '<p class="s2-avatar-crop__hint">Arraste a imagem para posicionar. O círculo mostra como o avatar vai ficar.</p></div>';
	foreach ( array( 'x', 'y', 'size' ) as $field ) {
		$html .= '<input type="hidden" name="s2_crop_' . $field . '" value="">';
	}
	$html .= '<p class="s2-avatar-form__error" role="alert" hidden></p>';
	$html .= '<p class="s2-avatar-form__buttons"><button type="submit" class="wp-element-button" name="openmu_season2_action" value="avatar_upload">Enviar avatar</button> '
		. '<button type="submit" class="wp-element-button s2-avatar-form__remove" name="openmu_season2_action" value="avatar_delete">Remover avatar</button></p>';
	$html .= '<p class="s2-avatar-panel__note">PNG, JPG ou WebP de até 2 MB. A imagem fica com 128x128 pixels e é publicada na hora; '
		. 'imagens ofensivas são removidas pela equipe. Até 10 envios por hora.</p>';
	return $html . '</form></section>';
}

/**
 * Adds the avatar section after the account block, on the account page of a logged-in player (not while a single
 * character is opened there).
 *
 * @param string $content The rendered block.
 * @param array  $block   The block.
 */
function openmu_season2_avatar_after_account( string $content, array $block ): string {
	if ( 'openmu/account' !== ( $block['blockName'] ?? '' ) || isset( $_GET['openmu_character'] ) ) { // phpcs:ignore WordPress.Security.NonceVerification.Recommended -- display only.
		return $content;
	}
	return $content . openmu_season2_avatar_panel();
}
add_filter( 'render_block', 'openmu_season2_avatar_after_account', 20, 2 );

/**
 * Registers the stylesheet and the script of the avatars.
 */
function openmu_season2_avatar_assets(): void {
	$base = plugin_dir_url( __FILE__ );
	wp_register_style( 'openmu-season2-avatars', $base . 'assets/avatars.css', array(), OPENMU_SEASON2_VERSION );
	wp_register_script( 'openmu-season2-avatars', $base . 'assets/avatar-crop.js', array(), OPENMU_SEASON2_VERSION, array( 'strategy' => 'defer', 'in_footer' => true ) );
}
add_action( 'init', 'openmu_season2_avatar_assets' );
