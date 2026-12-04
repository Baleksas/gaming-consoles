<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { RouterLink } from 'vue-router'
import FormField from './FormField.vue'
import type { ConsoleRequest, ManufacturerDto } from '@/types/api'
import { toNumberOrNull } from '@/utils/forms'

// Mirror API shape limits for native browser validation; business rules stay server-side.
const NAME_MAX_LENGTH = 100
const YEAR_MIN = 1850
const YEAR_MAX = 2100

const props = defineProps<{
  initialValues: ConsoleRequest
  manufacturers: ManufacturerDto[]
  fieldErrors: Record<string, string[]>
  submitting: boolean
  submitLabel: string
}>()

const emit = defineEmits<{ submit: [values: ConsoleRequest] }>()

const values = reactive<ConsoleRequest>({ ...props.initialValues })
// '' selects the placeholder; Vue omits the value attribute for null, which would defeat `required`.
const manufacturerId = ref<number | ''>(props.initialValues.manufacturerId ?? '')

function onSubmit() {
  emit('submit', {
    name: values.name,
    manufacturerId: toNumberOrNull(manufacturerId.value),
    releaseYear: toNumberOrNull(values.releaseYear),
    unitsSold: toNumberOrNull(values.unitsSold),
  })
}

function describedBy(field: string, hintId?: string) {
  const ids = [hintId, props.fieldErrors[field]?.length ? `${field}-error` : undefined]
  return ids.filter(Boolean).join(' ') || undefined
}

// Large counts are hard to check as raw digits, so echo the value with separators.
// Display only (browser locale, like the list); the input keeps the exact integer.
const unitsFormat = new Intl.NumberFormat()
const unitsSoldHint = computed(() =>
  typeof values.unitsSold === 'number' && Number.isFinite(values.unitsSold)
    ? unitsFormat.format(values.unitsSold)
    : null,
)
</script>

<template>
  <form class="form" @submit.prevent="onSubmit">
    <FormField id="name" label="Name" :errors="fieldErrors.name">
      <input
        id="name"
        v-model="values.name"
        required
        :maxlength="NAME_MAX_LENGTH"
        :aria-invalid="!!fieldErrors.name"
        :aria-describedby="describedBy('name')"
      />
    </FormField>

    <FormField id="manufacturerId" label="Manufacturer" :errors="fieldErrors.manufacturerId">
      <select
        id="manufacturerId"
        v-model="manufacturerId"
        required
        :aria-invalid="!!fieldErrors.manufacturerId"
        :aria-describedby="describedBy('manufacturerId')"
      >
        <option value="" disabled>Select a manufacturer</option>
        <option
          v-for="manufacturer in manufacturers"
          :key="manufacturer.id"
          :value="manufacturer.id"
        >
          {{ manufacturer.name }} (founded {{ manufacturer.foundedYear }})
        </option>
      </select>
    </FormField>

    <FormField id="releaseYear" label="Release year" :errors="fieldErrors.releaseYear">
      <input
        id="releaseYear"
        v-model.number="values.releaseYear"
        type="number"
        required
        :min="YEAR_MIN"
        :max="YEAR_MAX"
        step="1"
        :aria-invalid="!!fieldErrors.releaseYear"
        :aria-describedby="describedBy('releaseYear')"
      />
    </FormField>

    <FormField id="unitsSold" label="Units sold" :errors="fieldErrors.unitsSold">
      <input
        id="unitsSold"
        v-model.number="values.unitsSold"
        type="number"
        required
        min="0"
        step="1"
        :aria-invalid="!!fieldErrors.unitsSold"
        :aria-describedby="describedBy('unitsSold', unitsSoldHint ? 'unitsSold-hint' : undefined)"
      />
      <p v-if="unitsSoldHint" id="unitsSold-hint" class="field-hint">{{ unitsSoldHint }}</p>
    </FormField>

    <div class="form-actions">
      <button type="submit" :disabled="submitting">
        {{ submitting ? 'Saving…' : submitLabel }}
      </button>
      <RouterLink to="/consoles">Cancel</RouterLink>
    </div>
  </form>
</template>
