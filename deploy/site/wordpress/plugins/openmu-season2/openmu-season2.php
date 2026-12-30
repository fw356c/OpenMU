<?php
/**
 * Plugin Name: OpenMU Season 2
 * Description: Blocos do portal do servidor Season 2 (informações do servidor, ranking de guilds, Castle Siege, staff, VIP da conta, contagem da inauguração, atalhos, downloads e barra do celular) e avatares dos personagens. Usa a conexão do plugin OpenMU WP Connect.
 * Version: 0.6.0
 * Requires at least: 6.6
 * Requires PHP: 8.1
 * Requires Plugins: openmu-wp-connect
 * License: MIT
 * Text Domain: openmu-season2
 *
 * @package OpenMU_Season2
 */

defined( 'ABSPATH' ) || exit;

define( 'OPENMU_SEASON2_VERSION', '0.6.0' );
define( 'OPENMU_SEASON2_OPTION', 'openmu_season2' );

require_once __DIR__ . '/avatars.php';
require_once __DIR__ . '/downloads.php';
require_once __DIR__ . '/tab-bar.php';
require_once __DIR__ . '/login-panel.php';
require_once __DIR__ . '/rates.php';

/**
 * The settings with their defaults: the rates shown in the Server box, the opening of the server and the links
 * of the shortcut buttons. Edited in Settings > MU Season 2.
 *
 * @return array<string, string>
 */
function openmu_season2_settings(): array {
	$defaults = array(
		'version'   => 'Season 2',
		'exp'       => '',
		'drop'      => '',
		'max_level' => '400',
		'resets'    => '',
		'opening'   => '',
		'vip_url'   => '/vip/',
		'coins_url' => '/moedas/',
	);
	$stored   = get_option( OPENMU_SEASON2_OPTION, array() );
	return array_merge( $defaults, is_array( $stored ) ? array_intersect_key( array_map( 'strval', $stored ), $defaults ) : array() );
}

/**
 * The overview of the server (GET /api/website/overview), cached for two minutes; null while the site isn't
 * connected or the key lacks the function "Server overview".
 *
 * @return array<string, mixed>|null
 */
function openmu_season2_overview(): ?array {
	if ( ! function_exists( 'openmu_wp_connect_api_source' ) || null === openmu_wp_connect_api_source() ) {
		return null;
	}
	return openmu_wp_connect_api_cached_get( '/api/website/overview', array( 'guilds' => 10 ), 2 * MINUTE_IN_SECONDS );
}

/**
 * The game status (GET /api/website/status), cached for 30 seconds, like the plugin's own block.
 *
 * @return array<string, mixed>|null
 */
function openmu_season2_status(): ?array {
	if ( ! function_exists( 'openmu_wp_connect_api_source' ) || null === openmu_wp_connect_api_source() ) {
		return null;
	}
	return openmu_wp_connect_api_cached_get( '/api/website/status', array(), 30 );
}

/**
 * A guild mark as a small SVG: 64 hexadecimal digits, one palette index per cell, row by row
 * (the colours of the game client's guild mark palette; 0 is transparent).
 *
 * @param string|null $logo The mark from the API.
 * @param int         $size Width and height in pixels.
 */
function openmu_season2_guild_mark( ?string $logo, int $size = 24 ): string {
	static $palette = array(
		'', '#000000', '#808080', '#ffffff', '#ff0000', '#ff8000', '#ffff00', '#80ff00',
		'#00ff00', '#00ff80', '#00ffff', '#0080ff', '#0000ff', '#8000ff', '#ff00ff', '#ff0080',
	);
	if ( ! is_string( $logo ) || ! preg_match( '/^[0-9a-fA-F]{64}$/', $logo ) ) {
		return '<span class="s2-mark s2-mark--none" style="width:' . $size . 'px;height:' . $size . 'px" aria-hidden="true"></span>';
	}
	$cells = '';
	for ( $i = 0; $i < 64; $i++ ) {
		$color = $palette[ hexdec( $logo[ $i ] ) ];
		if ( '' !== $color ) {
			$cells .= sprintf( '<rect x="%d" y="%d" width="1" height="1" fill="%s"/>', $i % 8, intdiv( $i, 8 ), $color );
		}
	}
	return sprintf(
		'<svg class="s2-mark" width="%1$d" height="%1$d" viewBox="0 0 8 8" shape-rendering="crispEdges" aria-hidden="true">%2$s</svg>',
		$size,
		$cells
	);
}

/**
 * The frame of a box: a title bar and the content, in the look of the theme (class "s2-box").
 *
 * @param string $title   The title, not escaped yet.
 * @param string $content The inner markup, escaped.
 * @param string $class   An extra class.
 */
function openmu_season2_box( string $title, string $content, string $class = '' ): string {
	return '<section class="s2-box ' . esc_attr( $class ) . '"><h2 class="s2-box__title">' . esc_html( $title ) . '</h2>'
		. '<div class="s2-box__body">' . $content . '</div></section>';
}

/**
 * Markup of a line which tells that the data can't be shown right now.
 *
 * @param string $text The text.
 */
function openmu_season2_note( string $text ): string {
	return '<p class="s2-note">' . esc_html( $text ) . '</p>';
}

/**
 * Server box: online state and players, the rates of the settings and the totals of the overview.
 */
function openmu_season2_render_server_info(): string {
	$settings = openmu_season2_settings();
	$status   = openmu_season2_status();
	$overview = openmu_season2_overview();
	$online   = is_array( $status ) && array_filter( (array) ( $status['servers'] ?? array() ), fn( $s ) => is_array( $s ) && ! empty( $s['isOnline'] ) );
	$players  = is_array( $status ) ? (int) ( $status['players'] ?? 0 ) : 0;

	$rows = array(
		array( 'Versão', $settings['version'] ),
		array( 'Experiência', $settings['exp'] ),
		array( 'Drop', $settings['drop'] ),
		array( 'Level máximo', $settings['max_level'] ),
		array( 'Resets', $settings['resets'] ),
	);
	if ( is_array( $overview ) ) {
		$rows[] = array( 'Contas', number_format_i18n( (int) ( $overview['accounts'] ?? 0 ) ) );
		$rows[] = array( 'Personagens', number_format_i18n( (int) ( $overview['characters'] ?? 0 ) ) );
		$rows[] = array( 'Guilds', number_format_i18n( (int) ( $overview['guilds'] ?? 0 ) ) );
	}

	$html  = '<div class="s2-status ' . ( $online ? 'is-online' : 'is-offline' ) . '">';
	$html .= '<span class="s2-status__lamp" aria-hidden="true"></span>';
	$html .= '<span class="s2-status__text">' . ( $online ? 'Online' : 'Offline' ) . '</span>';
	$html .= '<span class="s2-status__players">' . esc_html( sprintf( _n( '%s jogador', '%s jogadores', $players, 'openmu-season2' ), number_format_i18n( $players ) ) ) . '</span></div>';
	$html .= '<table class="s2-table s2-table--pairs"><tbody>';
	foreach ( $rows as $row ) {
		if ( '' === trim( (string) $row[1] ) ) {
			continue;
		}
		$html .= '<tr><td>' . esc_html( $row[0] ) . '</td><td>' . esc_html( $row[1] ) . '</td></tr>';
	}
	$html .= '</tbody></table>';
	return openmu_season2_box( 'Servidor', $html, 's2-box--server' );
}

/**
 * Guild ranking: the best guilds of the overview with their marks.
 *
 * @param array $attributes Block attributes: limit.
 */
function openmu_season2_render_guild_ranking( array $attributes ): string {
	$limit    = max( 1, min( 10, (int) ( $attributes['limit'] ?? 5 ) ) );
	$overview = openmu_season2_overview();
	if ( ! is_array( $overview ) ) {
		return openmu_season2_box( 'Ranking de guilds', openmu_season2_note( 'O ranking de guilds não está disponível agora.' ), 's2-box--guilds' );
	}
	$guilds = array_slice( array_filter( (array) ( $overview['guildRanking'] ?? array() ), 'is_array' ), 0, $limit );
	if ( ! $guilds ) {
		return openmu_season2_box( 'Ranking de guilds', openmu_season2_note( 'Nenhuma guild ainda.' ), 's2-box--guilds' );
	}
	$html = '<table class="s2-table"><thead><tr><th>#</th><th></th><th>Guild</th><th>Score</th></tr></thead><tbody>';
	foreach ( $guilds as $guild ) {
		$html .= '<tr><td class="s2-rank">' . (int) ( $guild['rank'] ?? 0 ) . '</td>'
			. '<td>' . openmu_season2_guild_mark( $guild['logo'] ?? null, 20 ) . '</td>'
			. '<td><span class="s2-name">' . esc_html( (string) ( $guild['name'] ?? '' ) ) . '</span>'
			. '<span class="s2-sub">' . esc_html( sprintf( _n( '%s membro', '%s membros', (int) ( $guild['members'] ?? 0 ), 'openmu-season2' ), number_format_i18n( (int) ( $guild['members'] ?? 0 ) ) ) ) . '</span></td>'
			. '<td>' . esc_html( number_format_i18n( (int) ( $guild['score'] ?? 0 ) ) ) . '</td></tr>';
	}
	$html .= '</tbody></table>';
	return openmu_season2_box( 'Ranking de guilds', $html, 's2-box--guilds' );
}

/**
 * Castle Siege: the guild which owns the castle, with its mark and master.
 */
function openmu_season2_render_castle_siege(): string {
	$overview = openmu_season2_overview();
	if ( ! is_array( $overview ) ) {
		return openmu_season2_box( 'Castle Siege', openmu_season2_note( 'As informações do castelo não estão disponíveis agora.' ), 's2-box--castle' );
	}
	$owner = $overview['castleOwner'] ?? null;
	if ( ! is_array( $owner ) ) {
		return openmu_season2_box( 'Castle Siege', '<div class="s2-castle s2-castle--free">' . openmu_season2_guild_mark( null, 72 ) . '</div>' . openmu_season2_note( 'O castelo ainda não tem dono.' ), 's2-box--castle' );
	}
	$html  = '<div class="s2-castle">' . openmu_season2_guild_mark( $owner['logo'] ?? null, 72 ) . '</div>';
	$html .= '<table class="s2-table s2-table--pairs"><tbody>'
		. '<tr><td>Dono do castelo</td><td>' . esc_html( (string) ( $owner['name'] ?? '' ) ) . '</td></tr>'
		. '<tr><td>Guild master</td><td>' . ( isset( $owner['master'] ) ? openmu_season2_avatar( (string) $owner['master'], 22, 's2-avatar--inline' ) : '' ) . esc_html( (string) ( $owner['master'] ?? '-' ) ) . '</td></tr>'
		. '</tbody></table>';
	return openmu_season2_box( 'Castle Siege', $html, 's2-box--castle' );
}

/**
 * Staff: the game masters and whether they are in the game.
 */
function openmu_season2_render_staff(): string {
	$overview = openmu_season2_overview();
	if ( ! is_array( $overview ) ) {
		return openmu_season2_box( 'Staff', openmu_season2_note( 'A lista da staff não está disponível agora.' ), 's2-box--staff' );
	}
	$staff = array_filter( (array) ( $overview['staff'] ?? array() ), 'is_array' );
	if ( ! $staff ) {
		return openmu_season2_box( 'Staff', openmu_season2_note( 'Nenhum GM cadastrado.' ), 's2-box--staff' );
	}
	$html = '<table class="s2-table s2-table--pairs"><tbody>';
	foreach ( $staff as $member ) {
		$online = ! empty( $member['isOnline'] );
		$html  .= '<tr><td>' . openmu_season2_avatar( (string) ( $member['name'] ?? '' ), 22, 's2-avatar--inline' ) . esc_html( (string) ( $member['name'] ?? '' ) ) . '</td><td class="' . ( $online ? 's2-on' : 's2-off' ) . '">' . ( $online ? 'Online' : 'Offline' ) . '</td></tr>';
	}
	$html .= '</tbody></table>';
	return openmu_season2_box( 'Staff', $html, 's2-box--staff' );
}

/**
 * VIP of the logged-in player: "VIP até dd/mm/aaaa", "VIP permanente" or a link to the VIP page.
 * Nothing for visitors.
 */
function openmu_season2_render_vip(): string {
	if ( ! function_exists( 'openmu_wp_connect_account_current' ) ) {
		return '';
	}
	$account = openmu_wp_connect_account_current();
	if ( ! is_array( $account ) ) {
		return '';
	}
	$settings = openmu_season2_settings();
	if ( empty( $account['isVip'] ) ) {
		return '<p class="s2-vip s2-vip--free">Conta Free · <a href="' . esc_url( home_url( $settings['vip_url'] ) ) . '">Seja VIP</a></p>';
	}
	$until = (string) ( $account['vipUntil'] ?? '' );
	$time  = '' !== $until ? strtotime( (string) preg_replace( '/\.\d+/', '', $until ) ) : false;
	$text  = false !== $time ? sprintf( 'VIP até %s', wp_date( get_option( 'date_format' ), $time ) ) : 'VIP permanente';
	return '<p class="s2-vip s2-vip--active">' . esc_html( $text ) . '</p>';
}

/**
 * Countdown to the opening of the server (Settings > MU Season 2); nothing without a date or once it's past.
 */
function openmu_season2_render_countdown(): string {
	$opening = openmu_season2_settings()['opening'];
	if ( '' === $opening ) {
		return '';
	}
	try {
		$time = ( new DateTimeImmutable( $opening, wp_timezone() ) )->getTimestamp();
	} catch ( Exception $e ) {
		return '';
	}
	if ( $time <= time() ) {
		return '';
	}
	wp_enqueue_script( 'openmu-season2' );
	$cells = '';
	foreach ( array( 'd' => 'Dias', 'h' => 'Horas', 'm' => 'Min', 's' => 'Seg' ) as $unit => $label ) {
		$cells .= '<span class="s2-countdown__cell"><b data-unit="' . $unit . '">--</b><small>' . $label . '</small></span>';
	}
	return '<div class="s2-countdown" data-time="' . esc_attr( (string) $time ) . '"><span class="s2-countdown__title">Inauguração</span>'
		. '<span class="s2-countdown__cells">' . $cells . '</span>'
		. '<span class="s2-countdown__date">' . esc_html( wp_date( get_option( 'date_format' ) . ' ' . get_option( 'time_format' ), $time ) ) . '</span></div>';
}

/**
 * The start of the front page: what the server is, the buttons Download and Registrar and the links VIP and Moedas.
 */
function openmu_season2_render_shortcuts(): string {
	$settings = openmu_season2_settings();
	$items    = array(
		array( 'download', 'Baixar o jogo', 'PC e Android', home_url( '/download/' ) ),
		array( 'register', 'Criar conta', 'Grátis para jogar', home_url( '/account/' ) ),
		array( 'vip', 'VIP', 'Mais EXP e drop', home_url( $settings['vip_url'] ) ),
		array( 'coins', 'Moedas', 'Em breve', home_url( $settings['coins_url'] ) ),
	);
	$html = '<section class="s2-start"><h1 class="s2-start__title">' . esc_html( sprintf( 'MU %s no PC e no Android, com a mesma conta', $settings['version'] ) ) . '</h1>'
		. '<nav class="s2-shortcuts" aria-label="Atalhos">';
	foreach ( $items as $item ) {
		$html .= '<a class="s2-shortcut s2-shortcut--' . $item[0] . '" href="' . esc_url( $item[3] ) . '"><b>' . esc_html( $item[1] ) . '</b><small>' . esc_html( $item[2] ) . '</small></a>';
	}
	return $html . '</nav></section>';
}

/**
 * Status badge of the header: the name of the site, online or offline and the players in the game.
 */
function openmu_season2_render_status_badge(): string {
	$status  = openmu_season2_status();
	$online  = is_array( $status ) && array_filter( (array) ( $status['servers'] ?? array() ), fn( $s ) => is_array( $s ) && ! empty( $s['isOnline'] ) );
	$players = is_array( $status ) ? (int) ( $status['players'] ?? 0 ) : 0;
	return '<div class="s2-badge ' . ( $online ? 'is-online' : 'is-offline' ) . '">'
		. '<span class="s2-badge__name">' . esc_html( get_bloginfo( 'name' ) ) . '<i aria-hidden="true"></i></span>'
		. '<span class="s2-badge__players">' . ( $online ? esc_html( sprintf( 'Online: %s', number_format_i18n( $players ) ) ) : 'Offline' ) . '</span></div>';
}

/**
 * The classes of Season 2 with their art from the skin (uploads/openmu-season2-skin/full-class); nothing without it.
 */
function openmu_season2_render_classes(): string {
	$uploads = wp_upload_dir( null, false );
	$folder  = '/openmu-season2-skin/full-class/';
	$classes = array(
		'dw' => array( 'Dark Wizard', 'Magias de área e muito dano à distância.' ),
		'dk' => array( 'Dark Knight', 'Força bruta, muita vida e golpes em área.' ),
		'fe' => array( 'Elf', 'Arco, buffs de ataque e defesa e invocações.' ),
		'mg' => array( 'Magic Gladiator', 'Espada e magia. Liberado com um personagem level 220 na conta.' ),
		'dl' => array( 'Dark Lord', 'Comando, Dark Raven e Dark Horse. Liberado com um personagem level 250 na conta.' ),
	);
	$items = '';
	foreach ( $classes as $code => $class ) {
		if ( ! is_file( $uploads['basedir'] . $folder . $code . '.png' ) ) {
			return '';
		}
		$items .= '<figure class="s2-class"><img src="' . esc_url( $uploads['baseurl'] . $folder . $code . '.png' ) . '" alt="' . esc_attr( $class[0] ) . '" loading="lazy">'
			. '<figcaption><b>' . esc_html( $class[0] ) . '</b><span>' . esc_html( $class[1] ) . '</span></figcaption></figure>';
	}
	return openmu_season2_box( 'Classes', '<div class="s2-classes">' . $items . '</div>', 's2-box--classes' );
}

/**
 * Registers the blocks (rendered on the server; the theme places them in its templates and styles them) and the
 * countdown script.
 */
function openmu_season2_register(): void {
	$base = plugin_dir_url( __FILE__ );
	wp_register_script( 'openmu-season2', $base . 'assets/countdown.js', array(), OPENMU_SEASON2_VERSION, array( 'strategy' => 'defer', 'in_footer' => true ) );
	wp_register_script( 'openmu-season2-tab-bar', $base . 'assets/tab-bar.js', array(), OPENMU_SEASON2_VERSION, array( 'strategy' => 'defer', 'in_footer' => true ) );
	$blocks = array(
		'server-info'   => 'openmu_season2_render_server_info',
		'guild-ranking' => 'openmu_season2_render_guild_ranking',
		'castle-siege'  => 'openmu_season2_render_castle_siege',
		'staff'         => 'openmu_season2_render_staff',
		'vip'           => 'openmu_season2_render_vip',
		'countdown'     => 'openmu_season2_render_countdown',
		'shortcuts'     => 'openmu_season2_render_shortcuts',
		'status-badge'  => 'openmu_season2_render_status_badge',
		'classes'       => 'openmu_season2_render_classes',
		'server-rates'  => 'openmu_season2_render_server_rates',
		'vip-benefits'  => 'openmu_season2_render_vip_benefits',
		'downloads'     => 'openmu_season2_render_downloads',
		'tab-bar'       => 'openmu_season2_render_tab_bar',
	);
	foreach ( $blocks as $name => $callback ) {
		register_block_type(
			'openmu-season2/' . $name,
			array(
				'api_version'     => 3,
				'title'           => 'Season 2: ' . $name,
				'category'        => 'openmu',
				'attributes'      => array( 'limit' => array( 'type' => 'integer', 'default' => 5 ) ),
				'render_callback' => static fn( array $attributes ) => $callback( $attributes ),
			)
		);
	}
}
add_action( 'init', 'openmu_season2_register' );

/**
 * Settings > MU Season 2: the rates of the Server box, the opening and the links of the VIP and Moedas buttons.
 */
function openmu_season2_settings_page(): void {
	add_options_page( 'MU Season 2', 'MU Season 2', 'manage_options', 'openmu-season2', 'openmu_season2_settings_screen' );
}
add_action( 'admin_menu', 'openmu_season2_settings_page' );

/**
 * Registers the option with its sanitizer.
 */
function openmu_season2_register_setting(): void {
	register_setting(
		'openmu_season2',
		OPENMU_SEASON2_OPTION,
		array(
			'type'              => 'array',
			'sanitize_callback' => static function ( $value ): array {
				$clean = array();
				foreach ( array_keys( openmu_season2_settings() ) as $key ) {
					$clean[ $key ] = sanitize_text_field( (string) ( $value[ $key ] ?? '' ) );
				}
				return $clean;
			},
		)
	);
}
add_action( 'admin_init', 'openmu_season2_register_setting' );

/**
 * The settings screen.
 */
function openmu_season2_settings_screen(): void {
	$settings = openmu_season2_settings();
	$fields   = array(
		'version'   => array( 'Versão', 'Ex.: Season 2' ),
		'exp'       => array( 'Experiência', 'Ex.: 500x' ),
		'drop'      => array( 'Drop', 'Ex.: 40%' ),
		'max_level' => array( 'Level máximo', 'Ex.: 400' ),
		'resets'    => array( 'Resets', 'Ex.: no level 350' ),
		'opening'   => array( 'Inauguração', 'Data e hora no fuso do site, AAAA-MM-DD HH:MM (vazio = sem contagem)' ),
		'vip_url'   => array( 'Página do VIP', 'Caminho, ex.: /vip/' ),
		'coins_url' => array( 'Página de moedas', 'Caminho, ex.: /moedas/' ),
	);
	echo '<div class="wrap"><h1>MU Season 2</h1><form method="post" action="options.php">';
	settings_fields( 'openmu_season2' );
	echo '<table class="form-table">';
	foreach ( $fields as $key => $field ) {
		printf(
			'<tr><th><label for="s2-%1$s">%2$s</label></th><td><input class="regular-text" id="s2-%1$s" name="%3$s[%1$s]" value="%4$s"><p class="description">%5$s</p></td></tr>',
			esc_attr( $key ),
			esc_html( $field[0] ),
			esc_attr( OPENMU_SEASON2_OPTION ),
			esc_attr( $settings[ $key ] ),
			esc_html( $field[1] )
		);
	}
	echo '</table>';
	submit_button();
	echo '</form></div>';
}
