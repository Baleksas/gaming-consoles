import { createRouter, createWebHistory } from 'vue-router'
import ManufacturersListPage from '@/pages/ManufacturersListPage.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', redirect: '/manufacturers' },
    { path: '/manufacturers', name: 'manufacturers', component: ManufacturersListPage },
  ],
})

export default router
