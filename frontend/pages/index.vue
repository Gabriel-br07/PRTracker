<script setup lang="ts">
import type { ButtonProps, PageFeatureProps } from '@nuxt/ui'

const heroLinks = computed<ButtonProps[]>(() => [
  {
    label: 'Try the demo',
    to: '/demo',
    size: 'xl',
    trailingIcon: 'i-lucide-arrow-right'
  },
  {
    label: 'Log in',
    to: '/login',
    color: 'neutral',
    variant: 'outline',
    size: 'xl'
  }
])

const finalCtaLinks = computed<ButtonProps[]>(() => [
  {
    label: 'Open the demo',
    to: '/demo',
    size: 'lg',
    trailingIcon: 'i-lucide-layout-dashboard'
  },
  {
    label: 'Sign in',
    to: '/login',
    color: 'neutral',
    variant: 'outline',
    size: 'lg'
  }
])

const features = computed<PageFeatureProps[]>(() => [
  {
    title: 'Workspace visibility',
    description:
      'Group repositories and permissions by workspace so eng leaders and ICs see throughput, review load, and risk in one calm view.',
    icon: 'i-lucide-folder-kanban'
  },
  {
    title: 'Event-driven freshness',
    description:
      'Webhook-shaped updates keep signals current—fewer stale dashboards, faster “what changed?” answers.',
    icon: 'i-lucide-zap'
  },
  {
    title: 'GitHub-native setup',
    description:
      'Install the GitHub App and pick repos to track—no spreadsheet sprawl or mystery integrations.',
    icon: 'i-lucide-github'
  }
])
</script>

<template>
  <UPage>
    <!-- Hero -->
    <section class="relative overflow-hidden border-b border-default">
      <AppMarketingBackdrop variant="hero" />
      <UContainer class="relative z-10 py-14 sm:py-20 lg:py-24">
        <div class="grid items-center gap-12 lg:grid-cols-2 lg:gap-16 xl:gap-20">
          <div
            class="max-w-xl motion-safe:animate-marketing-enter motion-reduce:animate-none motion-reduce:opacity-100"
          >
            <p
              class="text-sm font-semibold uppercase tracking-wide text-primary sm:text-base"
            >
              PR & engineering intelligence
            </p>
            <h1
              class="mt-3 text-balance text-3xl font-bold tracking-tight text-highlighted sm:text-4xl lg:text-5xl"
            >
              The calm dashboard for pull requests that actually matter
            </h1>
            <p class="mt-5 max-w-prose text-pretty text-lg text-muted sm:text-xl">
              PRTracker gives engineering teams a single place to see PR and repo activity in
              context—so you spend less time chasing status in chat and issue noise, and more time
              shipping.
            </p>
            <div class="mt-8 flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-center">
              <UButton
                v-for="(link, i) in heroLinks"
                :key="i"
                v-bind="link"
                class="justify-center sm:min-w-44"
              />
            </div>
            <p class="mt-6 text-sm text-muted">
              Built for teams who outgrew ad-hoc spreadsheets and noisy feeds—but are not looking
              for another heavyweight bolt-on.
            </p>
          </div>
          <div
            class="motion-safe:animate-marketing-enter motion-safe:[animation-delay:140ms] motion-reduce:animate-none motion-reduce:opacity-100 motion-reduce:[animation-delay:0ms]"
          >
            <MarketingProductPreview />
          </div>
        </div>
      </UContainer>
    </section>

    <!-- Clarity vs noise -->
    <UPageSection class="border-b border-default bg-surface py-16 sm:py-20">
      <template #headline>
        <span class="text-primary">Why teams use it</span>
      </template>
      <template #title>
        Signal for leaders and builders—not another noisy feed
      </template>
      <template #description>
        Chat threads and issue backlogs hide the story of flow, risk, and review health. PRTracker is
        intentionally narrow: pull requests, repositories, and the signals around them—presented so
        you can decide what to do next.
      </template>

      <div class="mt-12 grid gap-6 lg:grid-cols-2">
        <UCard
          variant="subtle"
          class="ring ring-default transition duration-200 motion-safe:hover:-translate-y-0.5 motion-safe:hover:shadow-surface motion-reduce:transform-none"
        >
          <div class="space-y-3 p-1">
            <div class="flex items-center gap-2 text-muted">
              <UIcon name="i-lucide-message-circle-warning" class="size-5 shrink-0" />
              <span class="text-sm font-semibold uppercase tracking-wide">The noisy alternative</span>
            </div>
            <p class="text-base leading-relaxed text-muted">
              Chasing PR status across Slack, email, and GitHub notifications—easy to miss risk,
              hard to compare teams, and painful to report upward.
            </p>
          </div>
        </UCard>
        <UCard
          variant="subtle"
          class="ring-1 ring-primary/25 transition duration-200 motion-safe:hover:-translate-y-0.5 motion-safe:hover:shadow-marketing-card motion-reduce:transform-none"
        >
          <div class="space-y-3 p-1">
            <div class="flex items-center gap-2 text-primary">
              <UIcon name="i-lucide-focus" class="size-5 shrink-0" />
              <span class="text-sm font-semibold uppercase tracking-wide">PRTracker</span>
            </div>
            <p class="text-base leading-relaxed text-highlighted">
              One workspace-aware view tied to GitHub: what is open, what needs review, and where
              attention should go—without turning the product into a generic analytics grab bag.
            </p>
          </div>
        </UCard>
      </div>
    </UPageSection>

    <!-- Features -->
    <UPageSection
      headline="Product pillars"
      title="Everything you need to steer engineering work"
      description="Focused surfaces for throughput, freshness, and GitHub-native setup—designed for MVP clarity with room to grow."
      icon="i-lucide-sparkles"
      :features="features"
      class="py-16 sm:py-20"
    />

    <!-- Final CTA -->
    <UContainer class="py-14 sm:py-16">
      <MarketingFinalCta
        title="See the workspace model in action"
        description="Explore the demo, sign in with Google or GitHub, and create a workspace when you are ready to connect repositories."
        :links="finalCtaLinks"
      />
    </UContainer>
  </UPage>
</template>
