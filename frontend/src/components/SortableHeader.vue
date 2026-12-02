<script setup lang="ts">
import { computed } from 'vue'
import type { SortDirection } from '@/types/api'

const props = defineProps<{
  column: string
  label: string
  sort: string
  dir: SortDirection
  numeric?: boolean
}>()

defineEmits<{ sort: [column: string] }>()

const active = computed(() => props.sort === props.column)
</script>

<template>
  <th
    :class="{ numeric }"
    :aria-sort="active ? (dir === 'asc' ? 'ascending' : 'descending') : undefined"
  >
    <button type="button" class="sort" @click="$emit('sort', column)">
      {{ label }}<span v-if="active" aria-hidden="true">{{ dir === 'asc' ? ' ▲' : ' ▼' }}</span>
    </button>
  </th>
</template>
