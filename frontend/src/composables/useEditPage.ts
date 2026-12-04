import { ref, watch, type Ref } from 'vue'
import { useRouter } from 'vue-router'
import { toFormErrors, type FormErrors } from '@/api/http'
import { useNotice } from './useNotice'

interface EditPageOptions<TRequest> {
  // Getter for the route id; undefined means "create".
  id: () => number | undefined
  empty: () => TRequest
  load: (id: number) => Promise<TRequest>
  create: (values: TRequest) => Promise<unknown>
  update: (id: number, values: TRequest) => Promise<void>
  fields: readonly string[]
  listPath: string
}

// Shared load/save state for pages that create and edit one resource.
// Watches the id because Vue Router reuses the page component when only the param changes.
export function useEditPage<TRequest extends { name: string }>(
  options: EditPageOptions<TRequest>,
) {
  const router = useRouter()
  const { showNotice } = useNotice()

  const initialValues = ref(null) as Ref<TRequest | null>
  const loadError = ref<string | null>(null)
  const errors = ref<FormErrors>({ fields: {}, general: null })
  const submitting = ref(false)

  watch(
    options.id,
    async (id, _, onCleanup) => {
      let isCurrent = true
      onCleanup(() => {
        isCurrent = false
      })

      initialValues.value = null
      loadError.value = null
      errors.value = { fields: {}, general: null }

      if (id === undefined) {
        initialValues.value = options.empty()
        return
      }

      try {
        const values = await options.load(id)
        if (isCurrent) initialValues.value = values
      } catch (e) {
        if (isCurrent) loadError.value = e instanceof Error ? e.message : 'Unexpected error'
      }
    },
    { immediate: true },
  )

  async function save(values: TRequest) {
    const id = options.id()
    submitting.value = true
    errors.value = { fields: {}, general: null }
    try {
      if (id === undefined) {
        await options.create(values)
      } else {
        await options.update(id, values)
      }
      await router.push(options.listPath)
      // After navigating: the router clears the notice when a navigation starts.
      showNotice(`${id === undefined ? 'Created' : 'Saved'} ${values.name.trim()}.`)
    } catch (e) {
      errors.value = toFormErrors(e, options.fields)
    } finally {
      submitting.value = false
    }
  }

  return { initialValues, loadError, errors, submitting, save }
}
