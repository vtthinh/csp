<script setup>
import Toast from 'primevue/toast'
import ConfirmDialog from 'primevue/confirmdialog'
</script>

<template>
  <Toast position="top-right" />
  <Toast position="bottom-right" group="notif" />
  <ConfirmDialog />
  <RouterView />
</template>
