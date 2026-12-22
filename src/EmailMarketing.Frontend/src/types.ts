export interface Campaign {
  id: string;
  name: string;
  description: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
}

export type ConsentStatus = 'Unknown' | 'Confirmed' | 'Declined';

export interface Contact {
  id: string;
  email: string;
  name: string | null;
  attributes: Record<string, string>;
  isUnsubscribed: boolean;
  isBlacklisted: boolean;
  consentStatus: ConsentStatus;
  createdAt: string;
  updatedAt: string;
}

export type SegmentKind = 'Static' | 'Dynamic';

export type SegmentRuleOperator =
  | 'Equals'
  | 'NotEquals'
  | 'Contains'
  | 'StartsWith'
  | 'EndsWith'
  | 'Exists'
  | 'NotExists';

export interface SegmentRule {
  field: string;
  operator: SegmentRuleOperator;
  value: string | null;
}

export interface Segment {
  id: string;
  name: string;
  description: string | null;
  kind: SegmentKind;
  rules: SegmentRule[];
  createdAt: string;
  updatedAt: string;
}

export interface EmailTemplate {
  id: string;
  name: string;
  description: string | null;
  subject: string;
  htmlBody: string;
  textBody: string | null;
  createdAt: string;
  updatedAt: string;
}

export type MailingStatus =
  | 'Draft'
  | 'Scheduled'
  | 'Preparing'
  | 'Sending'
  | 'Paused'
  | 'Sent'
  | 'Cancelled'
  | 'Failed';

export interface MailingSegment {
  segmentId: string;
  include: boolean;
}

export interface Mailing {
  id: string;
  campaignId: string;
  templateId: string | null;
  name: string;
  subject: string;
  fromEmail: string;
  fromName: string | null;
  htmlBody: string;
  textBody: string | null;
  status: MailingStatus;
  segments: MailingSegment[];
  scheduledAt: string | null;
  startedAt: string | null;
  completedAt: string | null;
  lastError: string | null;
  createdAt: string;
  updatedAt: string;
}

export type RecipientStatus = 'Pending' | 'Sent' | 'Failed' | 'Skipped';

export interface Recipient {
  id: string;
  mailingId: string;
  contactId: string;
  email: string;
  name: string | null;
  publicToken: string;
  status: RecipientStatus;
  attempts: number;
  lastError: string | null;
  nextAttemptAt: string | null;
  sentAt: string | null;
  openedAt: string | null;
  clickedAt: string | null;
  clickCount: number;
  unsubscribedAt: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface MailingStatistics {
  total: number;
  pending: number;
  sent: number;
  failed: number;
  skipped: number;
  opened: number;
  unsubscribed: number;
  clicked: number;
  clickCount: number;
}

export interface SmtpSettings {
  host: string;
  port: number;
  useStartTls: boolean;
  useSsl: boolean;
  userName: string;
  passwordConfigured: boolean;
  trustedCertificateThumbprint: string | null;
  timeoutSeconds: number;
  replyToEmail: string | null;
  replyToName: string | null;
}

export interface EmailMarketingSettings {
  defaultFromEmail: string;
  defaultFromName: string | null;
  allowedFromEmails: string[];
  publicBaseUrl: string;
  openTrackingEnabled: boolean;
  clickTrackingEnabled: boolean;
  requireConsent: boolean;
  enableBackgroundWorker: boolean;
  pollingInterval: string;
  recipientsBatchSize: number;
  maxSendAttempts: number;
  retryDelay: string;
  unsubscribeFooterHtml: string;
  unsubscribeFooterText: string;
  smtp: SmtpSettings;
}
