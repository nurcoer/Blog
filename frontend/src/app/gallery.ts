import { Component, computed, input, signal } from '@angular/core';

/** Tek büyük görsel ve altında, birden fazlaysa, seçilebilen küçük görseller. */
@Component({
  selector: 'app-gallery',
  template: `
    <img class="main" [src]="current()" [alt]="title() + ' ekran görüntüsü'" loading="lazy" />
    @if (images().length > 1) {
      <div class="thumbs" role="group" [attr.aria-label]="title() + ' görselleri'">
        @for (src of images(); track src; let i = $index) {
          <button type="button" [attr.aria-pressed]="i === index()" [attr.aria-label]="i + 1 + '. görseli göster'" (click)="index.set(i)">
            <img [src]="src" alt="" loading="lazy" />
          </button>
        }
      </div>
    }
  `,
  styles: `
    :host { display: block; }
    .main { display: block; width: 100%; aspect-ratio: 16 / 10; object-fit: cover; object-position: top; border-radius: 6px; background: var(--deep); }
    .thumbs { display: grid; grid-template-columns: repeat(auto-fill, minmax(76px, 1fr)); gap: 8px; margin-top: 8px; }
    button { padding: 0; border: 0; border-radius: 4px; background: none; cursor: pointer; overflow: hidden; }
    button img { display: block; width: 100%; aspect-ratio: 16 / 10; object-fit: cover; object-position: top; opacity: 0.6; transition: opacity 0.2s; }
    button:hover img, button[aria-pressed='true'] img { opacity: 1; }
    button[aria-pressed='true'] { box-shadow: 0 0 0 3px var(--signal); }
  `,
})
export class Gallery {
  readonly images = input.required<string[]>();
  readonly title = input.required<string>();
  protected readonly index = signal(0);
  protected readonly current = computed(() => this.images()[Math.min(this.index(), this.images().length - 1)]);
}