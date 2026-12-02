<script setup lang="ts">
import { reactive } from 'vue'
import { RouterLink } from 'vue-router'
import FormField from './FormField.vue'
import type { ManufacturerRequest } from '@/types/api'

// Shape limits mirror the API (Manufacturer.*MaxLength, YearLimits) for instant browser
// feedback only. Business rules (no future year, unique name) are left to the API.
const TEXT_MAX_LENGTH = 100
const YEAR_MIN = 1850
const YEAR_MAX = 2100

const props = defineProps<{
  initialValues: ManufacturerRequest
  fieldErrors: Record<string, string[]>
  submitting: boolean
  submitLabel: string
}>()

const emit = defineEmits<{ submit: [values: ManufacturerRequest] }>()

const values = reactive<ManufacturerRequest>({ ...props.initialValues })

// v-model.number leaves an emptied input as ''; send null so the API reports "required".
function toNumberOrNull(value: number | string | null): number | null {
  return value === '' || value === null ? null : Number(value)
}

function onSubmit() {
  emit('submit', {
    name: values.name,
    country: values.country,
    headquartersCity: values.headquartersCity,
    foundedYear: toNumberOrNull(values.foundedYear),
    latitude: toNumberOrNull(values.latitude),
    longitude: toNumberOrNull(values.longitude),
  })
}

function describedBy(field: string) {
  return props.fieldErrors[field]?.length ? `${field}-error` : undefined
}
</script>

<template>
  <form class="form" @submit.prevent="onSubmit">
    <FormField id="name" label="Name" :errors="fieldErrors.name">
      <input
        id="name"
        v-model="values.name"
        required
        :maxlength="TEXT_MAX_LENGTH"
        :aria-invalid="!!fieldErrors.name"
        :aria-describedby="describedBy('name')"
      />
    </FormField>

    <FormField id="country" label="Country" :errors="fieldErrors.country">
      <input
        id="country"
        v-model="values.country"
        required
        :maxlength="TEXT_MAX_LENGTH"
        :aria-invalid="!!fieldErrors.country"
        :aria-describedby="describedBy('country')"
      />
    </FormField>

    <FormField
      id="headquartersCity"
      label="Headquarters city"
      :errors="fieldErrors.headquartersCity"
    >
      <input
        id="headquartersCity"
        v-model="values.headquartersCity"
        required
        :maxlength="TEXT_MAX_LENGTH"
        :aria-invalid="!!fieldErrors.headquartersCity"
        :aria-describedby="describedBy('headquartersCity')"
      />
    </FormField>

    <FormField id="foundedYear" label="Founded year" :errors="fieldErrors.foundedYear">
      <input
        id="foundedYear"
        v-model.number="values.foundedYear"
        type="number"
        required
        :min="YEAR_MIN"
        :max="YEAR_MAX"
        step="1"
        :aria-invalid="!!fieldErrors.foundedYear"
        :aria-describedby="describedBy('foundedYear')"
      />
    </FormField>

    <fieldset>
      <legend>Headquarters location</legend>
      <FormField id="latitude" label="Latitude" :errors="fieldErrors.latitude">
        <input
          id="latitude"
          v-model.number="values.latitude"
          type="number"
          required
          min="-90"
          max="90"
          step="any"
          :aria-invalid="!!fieldErrors.latitude"
          :aria-describedby="describedBy('latitude')"
        />
      </FormField>

      <FormField id="longitude" label="Longitude" :errors="fieldErrors.longitude">
        <input
          id="longitude"
          v-model.number="values.longitude"
          type="number"
          required
          min="-180"
          max="180"
          step="any"
          :aria-invalid="!!fieldErrors.longitude"
          :aria-describedby="describedBy('longitude')"
        />
      </FormField>
    </fieldset>

    <div class="form-actions">
      <button type="submit" :disabled="submitting">
        {{ submitting ? 'Saving…' : submitLabel }}
      </button>
      <RouterLink to="/manufacturers">Cancel</RouterLink>
    </div>
  </form>
</template>
