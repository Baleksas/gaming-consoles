<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { consoleFields, createConsole, getConsole, updateConsole } from '@/api/consoles'
import { getManufacturers } from '@/api/manufacturers'
import ConsoleForm from '@/components/ConsoleForm.vue'
import { useEditPage } from '@/composables/useEditPage'
import type { ConsoleRequest, ManufacturerDto } from '@/types/api'

const props = defineProps<{ id?: number }>()

const { initialValues, loadError, errors, submitting, save } = useEditPage<ConsoleRequest>({
  id: () => props.id,
  empty: () => ({ name: '', manufacturerId: null, releaseYear: null, unitsSold: null }),
  load: async (id) => {
    const dto = await getConsole(id)
    return {
      name: dto.name,
      manufacturerId: dto.manufacturerId,
      releaseYear: dto.releaseYear,
      unitsSold: dto.unitsSold,
    }
  },
  create: createConsole,
  update: updateConsole,
  fields: consoleFields,
  listPath: '/consoles',
})

// Dropdown options don't depend on the route id, so load them once.
const manufacturers = ref<ManufacturerDto[] | null>(null)
const manufacturersError = ref<string | null>(null)

onMounted(async () => {
  try {
    manufacturers.value = await getManufacturers()
  } catch (e) {
    manufacturersError.value = e instanceof Error ? e.message : 'Unexpected error'
  }
})
</script>

<template>
  <h1>{{ id === undefined ? 'New console' : 'Edit console' }}</h1>

  <template v-if="loadError || manufacturersError">
    <p role="alert" class="error">
      <template v-if="loadError">Could not load the console: {{ loadError }}</template>
      <template v-else>Could not load manufacturers: {{ manufacturersError }}</template>
    </p>
    <RouterLink to="/consoles">Back to consoles</RouterLink>
  </template>

  <p v-else-if="!initialValues || !manufacturers">Loading…</p>

  <template v-else>
    <p v-if="manufacturers.length === 0">
      Add a <RouterLink to="/manufacturers/new">manufacturer</RouterLink> before adding consoles.
    </p>
    <p v-if="errors.general" role="alert" class="error">{{ errors.general }}</p>
    <!-- Remount so the form reinitializes when the route ID changes. -->
    <ConsoleForm
      :key="id ?? 'new'"
      :initial-values="initialValues"
      :manufacturers="manufacturers"
      :field-errors="errors.fields"
      :submitting="submitting"
      :submit-label="id === undefined ? 'Create' : 'Save'"
      @submit="save"
    />
  </template>
</template>
