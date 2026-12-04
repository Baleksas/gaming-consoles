import { readonly, ref } from 'vue'

// One app-wide success message ("Saved NES."), shown under the header by App.vue.
// Module-level so an edit page can set it and the list page it navigates to still shows it.
// The router clears it when the next navigation starts.
const message = ref<string | null>(null)

export function useNotice() {
  return {
    notice: readonly(message),
    showNotice: (text: string) => {
      message.value = text
    },
    clearNotice: () => {
      message.value = null
    },
  }
}
