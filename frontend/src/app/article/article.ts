import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, ViewEncapsulation, computed, effect, inject, input, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { marked } from 'marked';
import { Gallery } from '../gallery';
import { Blog, DEVELOPMENT_LABEL, Entry, KIND_LABEL, isHosted, splitList, years } from '../blog';

@Component({
  selector: 'app-article',
  imports: [DatePipe, RouterLink, Gallery],
  encapsulation: ViewEncapsulation.None, // Markdown çıktısı da biçimlensin.
  template: `
    <nav class="wrap"><a routerLink="/">Çizelgeye dön</a></nav>
    <main class="wrap">
      @if (entry(); as e) {
        <p class="info">{{ label[e.kind] }}@if (!years(e)) {, <time [attr.datetime]="e.date">{{ e.date | date: 'd MMMM y' }}</time>}</p>
        <h1>{{ e.title }}</h1>
        @if (e.development; as d) { <p class="made">{{ developmentLabel[d] }}</p> }
        @if (years(e); as y) { <p class="years">{{ y }}@if (e.subtitle) {<span>{{ e.subtitle }}</span>}</p> }
        @else if (e.subtitle) { <p class="intro">{{ e.subtitle }}</p> }
        @if (e.summary) { <p class="intro">{{ e.summary }}</p> }
        @if (e.launchUrl) {
          @if (hosted(e.launchUrl)) {
            <a class="btn main" [routerLink]="['/ac', e.slug]">{{ e.kind === 'Game' ? 'Oyna' : 'Projeyi aç' }}</a>
          } @else {
            <a class="btn main" [href]="e.launchUrl" target="_blank" rel="noopener">{{ e.kind === 'Game' ? 'Oyna' : 'Projeyi aç' }}</a>
          }
        }
        @if (e.repoUrl) { <p class="repo"><a [href]="e.repoUrl" target="_blank" rel="noopener">GitHub'da aç</a></p> }
        @if (images().length) { <app-gallery class="cover" [images]="images()" [title]="e.title" /> }
        @if (html()) { <div class="prose" [innerHTML]="html()"></div> }
        @if (projects().length) {
          <section class="jobs">
            <h2>{{ e.kind === 'Job' ? 'Bu firmada geliştirdiğim projeler' : e.kind === 'Bootcamp' ? 'Bootcamp projelerim' : 'Kurs projelerim' }}</h2>
            @for (p of projects(); track $index) {
              <article>
                <div>
                  <h3>{{ p.title }}</h3>
                  @if (p.technologies.length) { <p class="tech">{{ p.technologies.join(', ') }}</p> }
                  @if (p.repoUrl) { <p class="repo"><a [href]="p.repoUrl" target="_blank" rel="noopener">GitHub<span class="sr">: {{ p.title }}</span></a></p> }
                </div>
                <div class="prose" [innerHTML]="p.html"></div>
              </article>
            }
          </section>
        }
      } @else if (error()) {
        <p role="alert">{{ error() }}</p>
      }
    </main>
  `,
  styles: `
    app-article { display: block; padding-bottom: 96px; }
    app-article nav a { display: inline-flex; align-items: center; min-height: 72px; font-weight: 600; color: var(--ink); text-underline-offset: 4px; }
    app-article main { padding-top: clamp(24px, 6vh, 72px); }
    app-article main > :not(.jobs) { max-width: 42rem; }
    app-article .info { margin: 0; color: var(--muted); }
    app-article h1 { margin: 12px 0 0; max-width: 20ch; font-size: clamp(2.2rem, 5vw, 4rem); line-height: 1.06; font-stretch: 112%; letter-spacing: -0.02em; text-wrap: balance; overflow-wrap: anywhere; }
    app-article .made { margin: 16px 0 0; font-weight: 650; color: var(--petrol); }
    app-article .repo { margin: 6px 0 0; }
    app-article .repo a { display: inline-flex; align-items: center; min-height: 44px; font-weight: 600; color: var(--ink); text-underline-offset: 4px; }
    app-article .sr { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }
    app-article .intro { margin: 20px 0 28px; font-size: 1.3rem; line-height: 1.5; color: var(--muted); }
    app-article .years { margin: 20px 0 0; font-size: 1.5rem; font-weight: 600; }
    app-article .years span { display: block; font-size: 1.15rem; font-weight: 400; color: var(--muted); }
    app-article .jobs { margin-top: 72px; }
    app-article .jobs > h2 { margin: 0 0 28px; font-size: clamp(1.6rem, 3vw, 2.2rem); line-height: 1.15; font-stretch: 108%; }
    app-article .jobs article { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 2fr); gap: 12px 48px; padding: 32px 0; border-top: 1px solid var(--hair); }
    app-article .jobs h3 { margin: 0; font-size: 1.35rem; line-height: 1.25; overflow-wrap: anywhere; }
    app-article .jobs .tech { margin: 8px 0 0; color: var(--muted); }
    app-article .jobs .prose { margin: 0; max-width: 42rem; }
    app-article .jobs .prose > :first-child { margin-top: 0; }
    @media (max-width: 720px) { app-article .jobs article { grid-template-columns: minmax(0, 1fr); } }
    app-article .cover { display: block; margin-top: 40px; }
    app-article .prose { margin-top: 40px; font-size: 1.125rem; line-height: 1.7; overflow-wrap: anywhere; }
    app-article .prose h2 { margin: 2em 0 0.4em; font-size: 1.55rem; line-height: 1.2; }
    app-article .prose img { max-width: 100%; }
    app-article .prose pre { overflow-x: auto; padding: 20px; border-radius: 6px; background: var(--deep); color: #fff; font-size: 0.95rem; }
    app-article .prose :not(pre) > code { padding: 0.1em 0.35em; border-radius: 4px; background: #e3eaec; font-size: 0.92em; }
  `,
})
export class Article {
  readonly slug = input.required<string>();
  private readonly blog = inject(Blog);
  private readonly pageTitle = inject(Title);
  protected readonly label = KIND_LABEL;
  protected readonly hosted = isHosted;
  protected readonly years = years;
  protected readonly developmentLabel = DEVELOPMENT_LABEL;
  protected readonly entry = signal<Entry | null>(null);
  protected readonly error = signal('');
  /** Angular [innerHTML] içeriği ayrıca temizler. */
  protected readonly html = computed(() => marked.parse(this.entry()?.body ?? '', { async: false }));

  protected readonly images = computed(() => {
    const e = this.entry();
    return e ? [...(e.coverUrl ? [e.coverUrl] : []), ...e.images] : [];
  });
  protected readonly projects = computed(() =>
    (this.entry()?.projects ?? []).map((p) => ({
      title: p.title,
      technologies: splitList(p.technologies),
      repoUrl: p.repoUrl,
      html: marked.parse(p.description, { async: false }),
    })),
  );

  constructor() {
    effect(() => void this.open(this.slug()));
  }

  private async open(slug: string) {
    try {
      const entry = await this.blog.get(slug);
      this.entry.set(entry);
      this.pageTitle.setTitle(`${entry.title} | NurBlog`);
    } catch (e) {
      const missing = e instanceof HttpErrorResponse && e.status === 404;
      this.error.set(missing ? 'Bu kayıt bulunamadı ya da yayından kaldırıldı.' : 'Yazı yüklenemedi. Biraz sonra yeniden deneyin.');
    }
  }
}