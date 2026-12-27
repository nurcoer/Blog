import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, effect, inject, input, signal, viewChild } from '@angular/core';
import { DomSanitizer, SafeResourceUrl, Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { Blog, isHosted } from '../blog';

/** Yüklenmiş oyunu ya da projeyi tam sayfa çalıştırır. */
@Component({
  selector: 'app-viewer',
  host: { '(window:message)': 'keep($event)' },
  imports: [RouterLink],
  template: `
    <header>
      <a routerLink="/">Çizelgeye dön</a>
      <h1>{{ title() }}</h1>
      @if (src()) { <button type="button" (click)="fullscreen()">Tam ekran</button> }
    </header>
    @if (src(); as url) {
      <iframe #frame [src]="url" [title]="title()" (load)="frame.focus()"
        sandbox="allow-scripts allow-forms allow-modals allow-popups allow-pointer-lock allow-downloads"
        allow="fullscreen; autoplay; gamepad"></iframe>
    } @else if (error()) {
      <p role="alert">{{ error() }}</p>
    }
  `,
  styles: `
    :host { position: fixed; inset: 0; display: grid; grid-template-rows: 56px minmax(0, 1fr); background: var(--deep); color: #fff; }
    header { display: grid; grid-template-columns: 1fr auto 1fr; align-items: center; gap: 16px; padding-inline: var(--pad); }
    h1 { margin: 0; font-size: 1.05rem; font-weight: 650; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    a, button { justify-self: start; display: inline-flex; align-items: center; min-height: 44px; padding: 0; border: 0; background: none; color: #fff; font: inherit; text-decoration: none; cursor: pointer; }
    button { justify-self: end; grid-column: 3; }
    a:hover, button:hover { text-decoration: underline; text-underline-offset: 4px; }
    :focus-visible { outline-color: var(--signal); }
    iframe { width: 100%; height: 100%; border: 0; outline: 0; animation: open 0.5s 0.05s cubic-bezier(0.2, 0.7, 0.2, 1) both; }
    @keyframes open { from { opacity: 0; transform: translateY(24px); } }
    p { place-self: center; padding: 24px; }
    @media (prefers-reduced-motion: reduce) { iframe { animation: none; } }
  `,
})
export class Viewer {
  readonly slug = input.required<string>();
  private readonly blog = inject(Blog);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly pageTitle = inject(Title);

  protected readonly title = signal('');
  protected readonly src = signal<SafeResourceUrl | null>(null);
  protected readonly error = signal('');
  private readonly frame = viewChild<ElementRef<HTMLIFrameElement>>('frame');

  constructor() {
    effect(() => void this.open(this.slug()));
  }

  private async open(slug: string) {
    try {
      const entry = await this.blog.get(slug);
      this.title.set(entry.title);
      this.pageTitle.setTitle(`${entry.title} | NurBlog`);
      // Yalnızca kendi içerik klasörümüzdeki adreslere güvenilir.
      if (isHosted(entry.launchUrl)) {
        // Oyun önceki kaydını adresin bu kısmından okur (bkz. ContentStore.StorageShim).
        const saved = localStorage.getItem(this.saveKey());
        const hash = saved ? '#nurblog=' + encodeURIComponent(saved) : '';
        this.src.set(this.sanitizer.bypassSecurityTrustResourceUrl(entry.launchUrl + hash));
      }
      else this.error.set('Bu kaydın burada açılacak bir sayfası yok.');
    } catch (e) {
      const missing = e instanceof HttpErrorResponse && e.status === 404;
      this.error.set(missing ? 'Bu kayıt bulunamadı ya da yayından kaldırıldı.' : 'Sayfa yüklenemedi. Biraz sonra yeniden deneyin.');
    }
  }

  /** Yalıtılmış oyunun skor ve ilerlemesini bu tarayıcıda, kendi anahtarı altında saklar. */
  protected keep(event: MessageEvent) {
    const data = event.data?.nurblogSave;
    if (!data || typeof data !== 'object' || event.source !== this.frame()?.nativeElement.contentWindow) return;
    const json = JSON.stringify(data);
    if (json.length > 1_000_000) return;
    try {
      localStorage.setItem(this.saveKey(), json);
    } catch {
      /* Depolama kapalı ya da dolu; oyun kayıtsız sürer. */
    }
  }

  private saveKey() {
    return `nurblog-kayit:${this.slug()}`;
  }

  protected async fullscreen() {
    const el = this.frame()?.nativeElement;
    await el?.requestFullscreen?.();
    el?.focus();
  }
}