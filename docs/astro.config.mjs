import { defineConfig } from 'astro/config';
import starlight from '@astrojs/starlight';
import react from '@astrojs/react';
import { LikeC4VitePlugin } from 'likec4/vite-plugin';

const site = process.env.SITE_URL || 'https://thallesteodoro.github.io';
const base = process.env.BASE_PATH || '/';

export default defineConfig({
  site,
  base,
  trailingSlash: 'always',
  integrations: [
    starlight({
      title: 'TicketReserver.IO',
      description:
        'High-concurrency event-driven ticket reservation platform (.NET 10, Kafka, Redis, PostgreSQL, OpenTelemetry)',
      defaultLocale: 'pt-br',
      locales: {
        'pt-br': {
          label: 'Português (BR)',
          lang: 'pt-BR',
        },
        en: {
          label: 'English',
          lang: 'en',
        },
      },
      social: [
        {
          icon: 'github',
          label: 'GitHub',
          href: 'https://github.com/ThallesTeodoro/TicketReserver.IO',
        },
      ],
      customCss: ['./src/styles/custom.css'],
      sidebar: [
        {
          label: 'Architecture',
          translations: { 'pt-BR': 'Arquitetura' },
          items: [
            {
              label: 'System Overview',
              translations: { 'pt-BR': 'Visão Geral do Sistema' },
              slug: 'architecture/overview',
            },
            {
              label: 'Clean Architecture & CQRS Lite',
              translations: { 'pt-BR': 'Clean Architecture & CQRS Lite' },
              slug: 'architecture/clean-arch-cqrs',
            },
            {
              label: 'Full-Stack Observability',
              translations: { 'pt-BR': 'Observabilidade Full-Stack' },
              slug: 'architecture/observability',
            },
          ],
        },
        {
          label: 'Flows & Sagas',
          translations: { 'pt-BR': 'Fluxos & Sagas' },
          items: [
            {
              label: 'Seat Hold & Concurrency',
              translations: { 'pt-BR': 'Seat Hold & Concorrência' },
              slug: 'flows/seat-hold-concurrency',
            },
            {
              label: 'Payment & Ticketing Saga',
              translations: { 'pt-BR': 'Saga Pagamento & Emissão' },
              slug: 'flows/payment-ticketing-saga',
            },
            {
              label: 'Auto-Refund Compensation Saga',
              translations: { 'pt-BR': 'Saga de Auto-Refund' },
              slug: 'flows/auto-refund-saga',
            },
            {
              label: '10-Minute Timeout Expiration',
              translations: { 'pt-BR': 'Expiração & Timeout (10 min)' },
              slug: 'flows/timeout-expiration',
            },
            {
              label: 'CDC-to-ElasticSearch Pipeline',
              translations: { 'pt-BR': 'Pipeline CDC -> ElasticSearch' },
              slug: 'flows/cdc-search-pipeline',
            },
          ],
        },
        {
          label: 'System Design ADRs',
          translations: { 'pt-BR': 'ADRs de System Design' },
          items: [
            {
              label: 'ADR-001: CQRS Lite without MediatR',
              translations: { 'pt-BR': 'ADR-001: CQRS Lite sem MediatR' },
              slug: 'adrs/001-cqrs-lite-without-mediatr',
            },
            {
              label: 'ADR-002: Redis Lock & noeviction',
              translations: { 'pt-BR': 'ADR-002: Redis Lock & noeviction' },
              slug: 'adrs/002-redis-lock-noeviction',
            },
            {
              label: 'ADR-003: Transactional Outbox vs Dual Write',
              translations: { 'pt-BR': 'ADR-003: Transactional Outbox vs Dual Write' },
              slug: 'adrs/003-outbox-vs-dual-write',
            },
            {
              label: 'ADR-004: Choreographed Saga & Auto-Refund',
              translations: { 'pt-BR': 'ADR-004: Saga Coreografada & Auto-Refund' },
              slug: 'adrs/004-choreographed-saga-auto-refund',
            },
            {
              label: 'ADR-005: Debezium CDC to ElasticSearch',
              translations: { 'pt-BR': 'ADR-005: Debezium CDC para ElasticSearch' },
              slug: 'adrs/005-cdc-debezium-elasticsearch',
            },
          ],
        },
        {
          label: 'Practical Validation',
          translations: { 'pt-BR': 'Validação Prática' },
          items: [
            {
              label: 'Local Setup (Docker Compose)',
              translations: { 'pt-BR': 'Execução Local (Docker Compose)' },
              slug: 'validation/local-setup',
            },
            {
              label: 'E2E & Load Testing (k6)',
              translations: { 'pt-BR': 'Testes E2E & Carga (k6)' },
              slug: 'validation/k6-load-testing',
            },
            {
              label: 'Kubernetes, Kustomize & KEDA',
              translations: { 'pt-BR': 'Kubernetes, Kustomize & KEDA' },
              slug: 'validation/kubernetes-keda',
            },
          ],
        },
      ],
    }),
    react(),
  ],
  vite: {
    plugins: [
      LikeC4VitePlugin({
        workspace: './architecture',
      }),
    ],
  },
});
