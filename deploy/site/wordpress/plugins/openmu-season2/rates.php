<?php
/**
 * The blocks of the pages Informações and VIP: the rates of the server, read from its configuration through the
 * overview of the API, so that they follow what the owner changes in the admin panel.
 *
 * @package OpenMU_Season2
 */

defined( 'ABSPATH' ) || exit;

/**
 * The combinations which the page shows, by the number the server gives them: group, name, a note and, for those with
 * rules in the code of the server instead of its configuration, the chance and the price.
 *
 * @return array<int, array{0: string, 1: string, 2?: string, 3?: string, 4?: string}>
 */
function openmu_season2_mixes(): array {
	return array(
		3  => array( 'Subir item', 'Item +10' ),
		4  => array( 'Subir item', 'Item +11' ),
		22 => array( 'Subir item', 'Item +12' ),
		23 => array( 'Subir item', 'Item +13' ),
		49 => array( 'Subir item', 'Item +14' ),
		50 => array( 'Subir item', 'Item +15' ),
		1  => array( 'Armas e asas', 'Chaos Weapon', 'Item +4 ou maior com additional' ),
		11 => array( 'Armas e asas', '1ª asa', 'Conforme o valor dos itens usados' ),
		7  => array( 'Armas e asas', '2ª asa', 'Conforme o valor dos itens usados' ),
		24 => array( 'Armas e asas', 'Cape of Lord', 'Conforme o valor dos itens usados' ),
		38 => array( 'Armas e asas', '3ª asa, etapa 1', 'Conforme o valor dos itens usados' ),
		39 => array( 'Armas e asas', '3ª asa, etapa 2', 'Conforme o valor dos itens usados' ),
		36 => array( 'Armas e asas', 'Opção de item 380', 'Item +4 a +6: 50% · +7 a +9: 60% · +10 ou maior: 70%', '50% a 70%' ),
		5  => array( 'Montarias e pets', 'Dinorant' ),
		13 => array( 'Montarias e pets', 'Dark Horse' ),
		14 => array( 'Montarias e pets', 'Dark Raven' ),
		25 => array( 'Montarias e pets', 'Fenrir, etapa 1' ),
		26 => array( 'Montarias e pets', 'Fenrir, etapa 2' ),
		27 => array( 'Montarias e pets', 'Fenrir, etapa 3' ),
		28 => array( 'Montarias e pets', 'Fenrir azul ou preto', 'Conforme o valor dos itens usados', 'até 79%', '10.000.000' ),
		8  => array( 'Convites e outros', 'Convite do Blood Castle', '', '80%', 'conforme o level' ),
		2  => array( 'Convites e outros', 'Convite do Devil Square', '+1 a +4: 80% · +5 ou maior: 70%', '70% a 80%', 'conforme o level' ),
		6  => array( 'Convites e outros', 'Fruta' ),
		15 => array( 'Convites e outros', 'Potion of Bless' ),
		16 => array( 'Convites e outros', 'Potion of Soul' ),
		17 => array( 'Convites e outros', 'Life Stone' ),
		33 => array( 'Convites e outros', 'Refinar Gemstone', 'Vira Jewel of Harmony' ),
		34 => array( 'Convites e outros', 'Refine Stone', 'Item excelente: 50% · item normal: 20%', '20% a 50%' ),
	);
}

/**
 * The rates of the overview; null without a connection, or while the server is older than the site.
 *
 * @return array<string, mixed>|null
 */
function openmu_season2_rates(): ?array {
	$overview = openmu_season2_overview();
	return is_array( $overview ) && is_array( $overview['rates'] ?? null ) ? $overview['rates'] : null;
}

/**
 * The entries of a list of the API.
 *
 * @param array  $data The object of the API.
 * @param string $key  The key of the list.
 * @return array<int, array<string, mixed>>
 */
function openmu_season2_list( array $data, string $key ): array {
	return array_values( array_filter( (array) ( $data[ $key ] ?? array() ), 'is_array' ) );
}

/**
 * A number in the format of the site, with decimals only when it has some.
 *
 * @param float $value The number.
 */
function openmu_season2_number( float $value ): string {
	return number_format_i18n( $value, floor( $value ) === $value ? 0 : ( floor( $value * 10 ) === $value * 10 ? 1 : 2 ) );
}

/**
 * A titled table. The first column holds the names.
 *
 * @param string   $title The title, not escaped yet.
 * @param string[] $head  The column titles; none for a table of names and values.
 * @param array    $rows  The rows, each a list of cells which aren't escaped yet; a row with one cell is a subtitle.
 * @param string   $class An extra class.
 */
function openmu_season2_rates_table( string $title, array $head, array $rows, string $class = '' ): string {
	if ( ! $rows ) {
		return '';
	}
	$html = '<section class="s2-rates__part ' . esc_attr( $class ) . '"><h3 class="s2-rates__title">' . esc_html( $title ) . '</h3>'
		. '<table class="s2-rates__table">';
	if ( $head ) {
		$html .= '<thead><tr><th scope="col">' . implode( '</th><th scope="col">', array_map( 'esc_html', $head ) ) . '</th></tr></thead>';
	}
	$html .= '<tbody>';
	foreach ( $rows as $row ) {
		if ( 1 === count( $row ) ) {
			$html .= '<tr class="s2-rates__group"><th scope="colgroup" colspan="' . count( $head ) . '">' . esc_html( $row[0] ) . '</th></tr>';
			continue;
		}
		$html .= '<tr><th scope="row">' . esc_html( array_shift( $row ) ) . '</th>';
		foreach ( $row as $index => $cell ) {
			$html .= '<td' . ( isset( $head[ $index + 1 ] ) ? ' data-label="' . esc_attr( $head[ $index + 1 ] ) . '"' : '' ) . '>' . esc_html( $cell ) . '</td>';
		}
		$html .= '</tr>';
	}
	return $html . '</tbody></table></section>';
}

/**
 * The range of resets of a tier, e.g. "1 a 50" or "151 em diante".
 *
 * @param int      $from The first number.
 * @param int|null $to   The last number.
 */
function openmu_season2_range( int $from, ?int $to ): string {
	return null === $to ? sprintf( '%s em diante', number_format_i18n( $from ) ) : sprintf( '%s a %s', number_format_i18n( $from ), number_format_i18n( $to ) );
}

/**
 * The rows of the points per reset: the range of resets, the points of a free and of a VIP account.
 *
 * @param array $rates The rates.
 */
function openmu_season2_reset_point_rows( array $rates ): array {
	$tiers = is_array( $rates['reset'] ?? null ) ? openmu_season2_list( $rates['reset'], 'points' ) : array();
	$rows  = array();
	foreach ( $tiers as $index => $tier ) {
		$to     = isset( $tiers[ $index + 1 ] ) ? (int) $tiers[ $index + 1 ]['fromReset'] - 1 : null;
		$rows[] = array(
			openmu_season2_range( (int) $tier['fromReset'], $to ),
			number_format_i18n( (int) $tier['points'] ),
			number_format_i18n( (int) $tier['vipPoints'] ),
		);
	}
	return $rows;
}

/**
 * The rows of the jewels: name, chance and what happens.
 *
 * @param array $rates The rates.
 */
function openmu_season2_jewel_rows( array $rates ): array {
	$names = array(
		'bless'            => array( 'Jewel of Bless', '' ),
		'soul'             => array( 'Jewel of Soul', '' ),
		'life'             => array( 'Jewel of Life', 'Coloca ou aumenta o additional; se falhar, o additional some' ),
		'harmony'          => array( 'Jewel of Harmony', 'Coloca a opção Harmony; se falhar, o item não perde nada' ),
		'lowerRefineStone' => array( 'Lower Refining Stone', 'Sobe a opção Harmony; se falhar, ela volta ao começo' ),
		'higherRefineStone' => array( 'Higher Refining Stone', 'Sobe a opção Harmony; se falhar, ela volta ao começo' ),
	);
	$rows  = array();
	foreach ( openmu_season2_list( $rates, 'jewels' ) as $jewel ) {
		$name = $names[ $jewel['jewel'] ?? '' ] ?? null;
		if ( null === $name ) {
			continue;
		}
		$rate   = (float) $jewel['successRate'];
		$chance = openmu_season2_number( $rate ) . '%';
		$note   = $name[1];
		if ( (int) $jewel['luckBonus'] > 0 && $rate < 100 ) {
			$chance .= sprintf( ' (%s%% com Luck)', openmu_season2_number( min( 100, $rate + (int) $jewel['luckBonus'] ) ) );
		}
		if ( isset( $jewel['maximumItemLevel'] ) ) {
			$note = sprintf( 'Sobe o item até +%d', (int) $jewel['maximumItemLevel'] );
			if ( $rate < 100 ) {
				$resets = (int) ( $jewel['resetsFromItemLevel'] ?? 0 );
				$note  .= '; se falhar, desce 1 level' . ( $resets > 0 ? sprintf( ' (de +%d para cima, volta a +0)', $resets ) : '' );
			}
		}
		$rows[] = array( $name[0], $chance, $note );
	}
	return $rows;
}

/**
 * The rows of the combinations by group: name, chance, note and price.
 *
 * @param array $rates The rates.
 */
function openmu_season2_mix_rows( array $rates ): array {
	$by_number = array_column( openmu_season2_list( $rates, 'mixes' ), null, 'number' );
	$rows      = array();
	$group     = '';
	foreach ( openmu_season2_mixes() as $number => $mix ) {
		if ( ! isset( $by_number[ $number ] ) ) {
			continue;
		}
		$data    = $by_number[ $number ];
		$rate    = (int) ( $data['successRate'] ?? 0 );
		$maximum = (int) $data['maximumSuccessRate'];
		$notes   = array_filter( array( $mix[2] ?? '' ) );
		if ( isset( $mix[3] ) ) {
			$chance = $mix[3];
		} elseif ( (int) $data['itemLevelBonus'] > 0 ) {
			$chance  = sprintf( '%d%% a %d%%', $rate, $maximum );
			$notes[] = sprintf( '+%d%% por level acima de +4', (int) $data['itemLevelBonus'] );
			$notes[] = sprintf( '+%d%% com Luck', (int) $data['luckBonus'] );
			$notes[] = sprintf( '+%d%% por Bless ou Soul', (int) $data['jewelBonus'] );
		} elseif ( $rate <= 1 ) {
			$chance = sprintf( 'até %d%%', $maximum );
		} else {
			$chance = $rate . '%';
			if ( (int) $data['luckBonus'] > 0 && $rate < $maximum ) {
				$chance .= sprintf( ' (%d%% com Luck)', min( $maximum, $rate + (int) $data['luckBonus'] ) );
			}
		}
		$bonuses = array();
		foreach ( array( 'excellentBonus' => 'excelente', 'ancientBonus' => 'ancient', 'guardianBonus' => 'de level 380' ) as $key => $kind ) {
			if ( 0 !== (int) $data[ $key ] ) {
				$bonuses[ (int) $data[ $key ] ][] = $kind;
			}
		}
		foreach ( $bonuses as $bonus => $kinds ) {
			$last    = array_pop( $kinds );
			$notes[] = sprintf( '%+d%% se for %s', $bonus, $kinds ? implode( ', ', $kinds ) . ' ou ' . $last : $last );
		}
		$price = $mix[4] ?? '';
		if ( '' === $price && (int) $data['pricePerPercent'] > 0 ) {
			$price = number_format_i18n( (int) $data['pricePerPercent'] ) . ' por 1%';
		} elseif ( '' === $price ) {
			$price = (int) $data['price'] > 0 ? number_format_i18n( (int) $data['price'] ) : 'grátis';
		}
		if ( $group !== $mix[0] ) {
			$group  = $mix[0];
			$rows[] = array( $group );
		}
		$rows[] = array( $mix[1], $chance, implode( ' · ', $notes ), $price );
	}
	return $rows;
}

/**
 * Page Informações: experience, drop, resets, jewels and the chaos machine.
 */
function openmu_season2_render_server_rates(): string {
	$rates = openmu_season2_rates();
	if ( null === $rates ) {
		return openmu_season2_note( 'As informações do servidor não estão disponíveis agora. Tente de novo em alguns minutos.' );
	}
	$settings = openmu_season2_settings();
	$reset    = is_array( $rates['reset'] ?? null ) ? $rates['reset'] : null;
	$rows     = array(
		array( 'Versão', $settings['version'] ),
		array( 'Experiência', openmu_season2_number( (float) $rates['experience'] ) . 'x' ),
	);
	if ( isset( $rates['itemDrop'] ) ) {
		$rows[] = array( 'Drop de itens', openmu_season2_number( (float) $rates['itemDrop'] ) . '%' );
	}
	$rows[] = array( 'Level máximo', number_format_i18n( (int) $rates['maximumLevel'] ) );
	if ( null !== $reset ) {
		$rows[] = array( 'Reset', sprintf( 'no level %d', (int) $reset['requiredLevel'] ) );
		$rows[] = array( 'Limite de resets', isset( $reset['limit'] ) ? number_format_i18n( (int) $reset['limit'] ) : 'sem limite' );
	}

	$experience = array();
	foreach ( openmu_season2_list( $rates, 'experienceByResets' ) as $tier ) {
		$percent      = (float) $tier['percent'];
		$experience[] = array(
			openmu_season2_range( (int) $tier['minimumResets'], isset( $tier['maximumResets'] ) ? (int) $tier['maximumResets'] : null ),
			openmu_season2_number( (float) $rates['experience'] * $percent / 100 ) . 'x',
		);
	}

	return '<div class="s2-rates"><div class="s2-rates__columns">'
		. openmu_season2_rates_table( 'Servidor', array(), $rows )
		. '<div>' . openmu_season2_rates_table( 'Experiência por resets', array( 'Resets', 'Experiência' ), $experience )
		. openmu_season2_rates_table( 'Pontos por reset', array( 'Reset', 'Free', 'VIP' ), openmu_season2_reset_point_rows( $rates ) ) . '</div></div>'
		. openmu_season2_rates_table( 'Joias', array( 'Joia', 'Chance', 'O que faz' ), openmu_season2_jewel_rows( $rates ), 's2-rates__part--wide' )
		. openmu_season2_rates_table( 'Chaos Machine', array( 'Combinação', 'Chance', 'Detalhes', 'Zen' ), openmu_season2_mix_rows( $rates ), 's2-rates__part--wide' )
		. '</div>';
}

/**
 * Page VIP: what a VIP account gets compared with a free one.
 */
function openmu_season2_render_vip_benefits(): string {
	$rates = openmu_season2_rates();
	if ( null === $rates ) {
		return openmu_season2_note( 'As vantagens do VIP não estão disponíveis agora. Tente de novo em alguns minutos.' );
	}
	$rows       = array();
	$experience = (float) $rates['experience'];
	$bonus      = (float) $rates['vipExperienceBonus'];
	if ( $bonus > 0 ) {
		$rows[] = array(
			'Experiência',
			openmu_season2_number( $experience ) . 'x',
			sprintf( '%sx (+%s%%)', openmu_season2_number( $experience * ( 1 + $bonus / 100 ) ), openmu_season2_number( $bonus ) ),
		);
	}
	if ( (float) $rates['vipItemDropBonus'] > 0 ) {
		$rows[] = array( 'Drop de itens', 'normal', sprintf( '+%s%%', openmu_season2_number( (float) $rates['vipItemDropBonus'] ) ) );
	}
	foreach ( openmu_season2_reset_point_rows( $rates ) as $tier ) {
		if ( $tier[1] !== $tier[2] ) {
			$rows[] = array( sprintf( 'Pontos por reset (%s)', $tier[0] ), $tier[1], $tier[2] );
		}
	}
	if ( ! empty( $rates['reset']['vipKeepsPosition'] ) ) {
		$rows[] = array( 'Continua no mesmo lugar ao resetar', 'Não', 'Sim' );
	}
	$limits = array(
		'offlineLevelingHours' => array( 'Upar offline (/offlevel)', 'até %s h', 'sem limite' ),
		'offlineStoreHours'    => array( 'Loja offline (/offstore)', 'até %s h', '-' ),
		'vaultPages'           => array( 'Páginas do baú', '%s', '-' ),
	);
	foreach ( openmu_season2_list( $rates, 'accountLimits' ) as $limit ) {
		$text = $limits[ $limit['limit'] ?? '' ] ?? null;
		if ( null === $text || (int) $limit['free'] === (int) $limit['vip'] ) {
			continue;
		}
		$value  = static fn( int $count ): string => $count > 0 ? sprintf( $text[1], number_format_i18n( $count ) ) : $text[2];
		$rows[] = array( $text[0], $value( (int) $limit['free'] ), $value( (int) $limit['vip'] ) );
	}
	return '<div class="s2-rates">' . openmu_season2_rates_table( 'Vantagens do VIP', array( 'Vantagem', 'Free', 'VIP' ), $rows, 's2-rates__part--vip' ) . '</div>';
}
