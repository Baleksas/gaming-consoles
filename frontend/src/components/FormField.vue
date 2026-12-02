<script setup lang="ts">
defineProps<{
  id: string
  label: string
  errors?: string[]
}>()
</script>

<template>
  <div class="field">
    <label :for="id">{{ label }}</label>
    <slot />
    <p v-if="errors?.length" :id="`${id}-error`" class="field-error">{{ errors.join(' ') }}</p>
  </div>
</template>
