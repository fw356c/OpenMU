<?php
/**
 * The Download page: the newest client for the PC and for Android. The builds are GitHub Releases of the client's
 * repository (tags season2-pc-<n> and season2-android-<n>), so a new build shows up here by itself.
 *
 * @package OpenMU_Season2
 */

defined( 'ABSPATH' ) || exit;

const OPENMU_SEASON2_CLIENT_REPO        = 'fw356c/MuMain';
const OPENMU_SEASON2_RELEASES_TRANSIENT = 'openmu_season2_releases';
const OPENMU_SEASON2_RELEASES_OPTION    = 'openmu_season2_releases_last';

/**
 * The newest release of each client: version, link, size and time. The last good answer stays in an option, for when
 * GitHub doesn't answer; a client without any known release is missing.
 *
 * @return array<string, array{version: string, url: string, size: int, time: int}>
 */
function openmu_season2_client_releases(): array {
	$cached = get_transient( OPENMU_SEASON2_RELEASES_TRANSIENT );
	if ( is_array( $cached ) ) {
		return $cached;
	}

	$last     = get_option( OPENMU_SEASON2_RELEASES_OPTION, array() );
	$last     = is_array( $last ) ? $last : array();
	$response = wp_remote_get(
		'https://api.github.com/repos/' . OPENMU_SEASON2_CLIENT_REPO . '/releases?per_page=30',
		array(
			'timeout' => 5,
			'headers' => array( 'Accept' => 'application/vnd.github+json' ),
		)
	);
	$answer   = 200 === wp_remote_retrieve_response_code( $response ) ? json_decode( wp_remote_retrieve_body( $response ), true ) : null;
	$found    = is_array( $answer ) ? openmu_season2_newest_releases( $answer ) : array();
	$releases = array_merge( $last, $found );
	if ( $found && $releases !== $last ) {
		update_option( OPENMU_SEASON2_RELEASES_OPTION, $releases, false );
	}
	set_transient( OPENMU_SEASON2_RELEASES_TRANSIENT, $releases, $found ? 10 * MINUTE_IN_SECONDS : 2 * MINUTE_IN_SECONDS );
	return $releases;
}

/**
 * Picks the newest release of each client from GitHub's answer.
 *
 * @param array $answer The decoded list of releases.
 * @return array<string, array{version: string, url: string, size: int, time: int}>
 */
function openmu_season2_newest_releases( array $answer ): array {
	$clients = array(
		'pc'      => array( '/^season2-pc-(\d+)$/', '/^MuMain-season2-pc-full\.zip$/' ),
		'android' => array( '/^season2-android-(\d+)$/', '/^MuMain-\d+\.apk$/' ),
	);
	$newest  = array();
	$builds  = array();
	foreach ( $answer as $release ) {
		if ( ! is_array( $release ) || ! empty( $release['draft'] ) ) {
			continue;
		}
		foreach ( $clients as $client => list( $tag, $file ) ) {
			if ( ! preg_match( $tag, (string) ( $release['tag_name'] ?? '' ), $match ) || (int) $match[1] <= ( $builds[ $client ] ?? 0 ) ) {
				continue;
			}
			foreach ( (array) ( $release['assets'] ?? array() ) as $asset ) {
				$url = (string) ( $asset['browser_download_url'] ?? '' );
				if ( ! preg_match( $file, (string) ( $asset['name'] ?? '' ) ) || ! str_starts_with( $url, 'https://github.com/' . OPENMU_SEASON2_CLIENT_REPO . '/' ) ) {
					continue;
				}
				$builds[ $client ] = (int) $match[1];
				$newest[ $client ] = array(
					'version' => '0.1.' . $match[1],
					'url'     => $url,
					'size'    => (int) ( $asset['size'] ?? 0 ),
					'time'    => (int) strtotime( (string) ( $release['published_at'] ?? '' ) ),
				);
			}
		}
	}
	return $newest;
}

/**
 * The downloads: a card for each client with its version, size, button and first steps.
 */
function openmu_season2_render_downloads(): string {
	$releases = openmu_season2_client_releases();
	$clients  = array(
		'android' => array(
			'title'  => 'Celular Android',
			'needs'  => 'Android 7 ou mais novo, 64 bits',
			'button' => 'Baixar para Android',
			'steps'  => array(
				'Baixe o aplicativo, de preferência no Wi-Fi.',
				'Toque no arquivo baixado. Se o celular pedir, permita instalar apps desta fonte.',
				'Abra o MU e entre com a sua conta.',
			),
		),
		'pc'      => array(
			'title'  => 'PC',
			'needs'  => 'Windows 10 ou 11, 64 bits',
			'button' => 'Baixar para PC',
			'steps'  => array(
				'Baixe o jogo e extraia o arquivo numa pasta, por exemplo C:\MU.',
				'Abra o MuLauncher.exe, sempre por ele: é o launcher que mantém o jogo atualizado.',
				'Clique em Jogar e entre com a sua conta.',
			),
		),
	);

	$html = '';
	foreach ( $clients as $client => $text ) {
		$release = $releases[ $client ] ?? null;
		$html   .= '<section class="s2-download s2-download--' . $client . '">'
			. '<div class="s2-download__head">' . openmu_season2_icon( $client ) . '<div><h2 class="s2-download__title">' . esc_html( $text['title'] ) . '</h2>'
			. '<p class="s2-download__needs">' . esc_html( $text['needs'] ) . '</p></div></div>';
		if ( $release ) {
			$html .= '<a class="s2-download__button" href="' . esc_url( $release['url'] ) . '">' . esc_html( $text['button'] )
				. '<small>' . esc_html( size_format( $release['size'] ) ) . '</small></a>'
				. '<p class="s2-download__version">' . esc_html( sprintf( 'Versão %1$s, de %2$s', $release['version'], wp_date( get_option( 'date_format' ), $release['time'] ) ) ) . '</p>';
		} else {
			$html .= openmu_season2_note( 'O download não está disponível agora. Tente de novo em alguns minutos.' );
		}
		$html .= '<ol class="s2-download__steps">';
		foreach ( $text['steps'] as $step ) {
			$html .= '<li>' . esc_html( $step ) . '</li>';
		}
		$html .= '</ol></section>';
	}

	return '<div class="s2-downloads">' . $html . '</div>'
		. '<p class="s2-downloads__note"><strong>Já tem o jogo?</strong> Não precisa baixar de novo: abra o launcher no PC ou o aplicativo no celular, e ele se atualiza.</p>'
		. '<p class="s2-downloads__note"><strong>Ainda não tem conta?</strong> <a href="' . esc_url( home_url( '/account/' ) ) . '">Crie a sua</a>. A mesma conta vale no PC e no celular.</p>';
}
