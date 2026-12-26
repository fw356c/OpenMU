// Round preview of the avatar form (plugin OpenMU Season 2): the player drags and zooms the picture inside a circle,
// and the square around the circle is sent as s2_crop_x, s2_crop_y and s2_crop_size, in pixels of the picture as
// the browser shows it (upright). Without this script the server takes the square around the centre.
( function () {
	document.querySelectorAll( '.s2-avatar-form' ).forEach( function ( form ) {
		var input = form.querySelector( 'input[type=file]' );
		var box = form.querySelector( '.s2-avatar-crop' );
		var canvas = form.querySelector( '.s2-avatar-crop__canvas' );
		var zoom = form.querySelector( '.s2-avatar-crop__zoom input' );
		var error = form.querySelector( '.s2-avatar-form__error' );
		var maxBytes = parseInt( form.getAttribute( 'data-max-bytes' ), 10 ) || 2097152;
		var fields = {
			x: form.querySelector( 'input[name=s2_crop_x]' ),
			y: form.querySelector( 'input[name=s2_crop_y]' ),
			size: form.querySelector( 'input[name=s2_crop_size]' ),
		};
		if ( ! input || ! canvas || ! canvas.getContext ) {
			return;
		}
		var context = canvas.getContext( '2d' );
		var view = canvas.width;
		var image = null;
		var url = null;
		// The square which is cut out, in pixels of the picture.
		var crop = { x: 0, y: 0, size: 0 };

		function showError( text ) {
			error.textContent = text;
			error.hidden = ! text;
		}

		function clamp() {
			var max = Math.min( image.naturalWidth, image.naturalHeight );
			crop.size = Math.max( 1, Math.min( crop.size, max ) );
			crop.x = Math.max( 0, Math.min( crop.x, image.naturalWidth - crop.size ) );
			crop.y = Math.max( 0, Math.min( crop.y, image.naturalHeight - crop.size ) );
		}

		function draw() {
			clamp();
			context.clearRect( 0, 0, view, view );
			context.drawImage( image, crop.x, crop.y, crop.size, crop.size, 0, 0, view, view );
			// Darkens the corners outside of the circle.
			context.save();
			context.fillStyle = 'rgba(0, 0, 0, 0.6)';
			context.beginPath();
			context.rect( 0, 0, view, view );
			context.arc( view / 2, view / 2, view / 2 - 1, 0, Math.PI * 2, true );
			context.fill();
			context.strokeStyle = '#e8c574';
			context.lineWidth = 2;
			context.beginPath();
			context.arc( view / 2, view / 2, view / 2 - 1, 0, Math.PI * 2 );
			context.stroke();
			context.restore();
			fields.x.value = Math.round( crop.x );
			fields.y.value = Math.round( crop.y );
			fields.size.value = Math.max( 1, Math.floor( crop.size ) );
			// Rounding must not push the square out of the picture.
			if ( +fields.x.value + +fields.size.value > image.naturalWidth ) {
				fields.x.value = image.naturalWidth - fields.size.value;
			}
			if ( +fields.y.value + +fields.size.value > image.naturalHeight ) {
				fields.y.value = image.naturalHeight - fields.size.value;
			}
		}

		function reset() {
			image = null;
			box.hidden = true;
			fields.x.value = fields.y.value = fields.size.value = '';
		}

		input.addEventListener( 'change', function () {
			showError( '' );
			reset();
			var file = input.files && input.files[ 0 ];
			if ( ! file ) {
				return;
			}
			if ( [ 'image/png', 'image/jpeg', 'image/webp' ].indexOf( file.type ) < 0 ) {
				showError( 'Escolha um PNG, JPG ou WebP.' );
				return;
			}
			if ( file.size > maxBytes ) {
				showError( 'A imagem passa de 2 MB. Escolha uma menor.' );
				return;
			}
			if ( url ) {
				URL.revokeObjectURL( url );
			}
			url = URL.createObjectURL( file );
			var loading = new Image();
			loading.onload = function () {
				image = loading;
				zoom.value = 1;
				crop.size = Math.min( image.naturalWidth, image.naturalHeight );
				crop.x = ( image.naturalWidth - crop.size ) / 2;
				crop.y = ( image.naturalHeight - crop.size ) / 2;
				box.hidden = false;
				draw();
			};
			loading.onerror = function () {
				showError( 'Não consegui abrir essa imagem.' );
			};
			loading.src = url;
		} );

		zoom.addEventListener( 'input', function () {
			if ( ! image ) {
				return;
			}
			var centreX = crop.x + crop.size / 2;
			var centreY = crop.y + crop.size / 2;
			crop.size = Math.min( image.naturalWidth, image.naturalHeight ) / parseFloat( zoom.value );
			crop.x = centreX - crop.size / 2;
			crop.y = centreY - crop.size / 2;
			draw();
		} );

		var drag = null;
		canvas.addEventListener( 'pointerdown', function ( event ) {
			if ( ! image ) {
				return;
			}
			drag = { x: event.clientX, y: event.clientY };
			canvas.setPointerCapture( event.pointerId );
		} );
		canvas.addEventListener( 'pointermove', function ( event ) {
			if ( ! drag ) {
				return;
			}
			// Pixels of the picture per pixel on the screen.
			var scale = crop.size / canvas.getBoundingClientRect().width;
			crop.x -= ( event.clientX - drag.x ) * scale;
			crop.y -= ( event.clientY - drag.y ) * scale;
			drag = { x: event.clientX, y: event.clientY };
			draw();
		} );
		[ 'pointerup', 'pointercancel' ].forEach( function ( name ) {
			canvas.addEventListener( name, function () {
				drag = null;
			} );
		} );

		form.addEventListener( 'submit', function ( event ) {
			var button = event.submitter;
			if ( button && button.value === 'avatar_delete' ) {
				if ( ! window.confirm( 'Remover o avatar deste personagem?' ) ) {
					event.preventDefault();
				}
				return;
			}
			if ( ! input.files || ! input.files[ 0 ] ) {
				event.preventDefault();
				showError( 'Escolha uma imagem primeiro.' );
			} else if ( ! error.hidden ) {
				event.preventDefault();
			}
		} );
	} );
} )();
